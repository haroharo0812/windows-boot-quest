using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace WinBootQuest.Core.Lab;

/// <summary>起動のころに生まれたプロセス 1 つ。</summary>
public sealed record ProcEntry(int Pid, int ParentPid, string Name, int Session, DateTime Created);

/// <summary>PCI デバイス 1 つ (名前・VEN/DEV・ドライバー)。</summary>
public sealed record PciDevice(string Name, string Ids, string Service)
{
    public string Vendor => Ids.StartsWith("VEN_", StringComparison.Ordinal) && Ids.Length >= 8 ? Ids[4..8] : "";
    public string Device => Ids.Contains("DEV_") ? Ids[(Ids.IndexOf("DEV_", StringComparison.Ordinal) + 4)..].Split('&')[0] : "";
}

/// <summary>SQL Server 関係のサービス 1 つ。</summary>
public sealed record SqlService(string Name, string State, string StartMode, bool Delayed, int Pid);

/// <summary>
/// この PC 1 台分の調査結果。PowerShell の診断 (Values)、API で読んだデバイスツリー・ACPI 表・SMBIOS、
/// 自分のプロセスの DLL、実験の結果をまとめて持つ。%APPDATA%\WinBootQuest\machine.json に残る。
/// </summary>
public sealed class MachineSnapshot
{
    public DateTime CapturedAt { get; set; }
    public string Note { get; set; } = "";
    public Dictionary<string, string> Values { get; set; } = [];
    public List<DeviceNode> Tree { get; set; } = [];
    public List<string> Acpi { get; set; } = [];
    public List<SmbiosStructure> Smbios { get; set; } = [];
    public List<string> Modules { get; set; } = [];
    public Dictionary<string, List<string>> Experiments { get; set; } = [];

    [JsonIgnore] public bool IsBundled { get; set; }

    public string this[string key] => Values.TryGetValue(key, out var v) ? v : "";

    [JsonIgnore] public bool IsComplete => this["end"] == "ok";

    public static Dictionary<string, string> ParseValues(string output)
    {
        var d = new Dictionary<string, string>();
        foreach (var line in output.Replace("\r", "").Split('\n'))
        {
            var eq = line.IndexOf('=');
            if (eq <= 0) continue;
            var key = line[..eq].Trim();
            if (key.Contains(' ')) continue;
            d[key] = line[(eq + 1)..].Trim();
        }
        return d;
    }

    /// <summary>実験の出力から key=value の行だけ。</summary>
    public static List<string> ParseLines(string output) =>
        output.Replace("\r", "").Split('\n').Select(l => l.Trim()).Where(l => l.Contains('=')).ToList();

    /*---------------------------------------------------------------- 起動の記録 */

    /// <summary>"A=1;B=2" の形 (イベントのデータ) を辞書に。</summary>
    public static Dictionary<string, string> Pairs(string s) =>
        s.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Split('=', 2)).Where(a => a.Length == 2)
            .GroupBy(a => a[0].Trim()).ToDictionary(g => g.Key, g => g.First()[1].Trim());

    /// <summary>
    /// Kernel-Boot イベント 30 のファームウェア計測 (ミリ秒、リセットからの経過):
    /// ResetEndStart / LoadOSImageStart / StartOSImageStart / ExitBootServicesEntry / ExitBootServicesExit。
    /// </summary>
    [JsonIgnore]
    public IReadOnlyDictionary<string, long> FirmwareTimes =>
        Pairs(this["kb.30"]).Where(kv => long.TryParse(kv.Value, out _)).ToDictionary(kv => kv.Key, kv => long.Parse(kv.Value));

    [JsonIgnore] public string LoadOptions => Pairs(this["kb.27"]).GetValueOrDefault("LoadOptions", "").Trim();

    /// <summary>Kernel-Boot 27 の BootType (0x0 = フルブート / 0x1 = 高速スタートアップ / 0x2 = 休止からの再開、とされる)。</summary>
    [JsonIgnore] public int? BootType => int.TryParse(Pairs(this["kb.27"]).GetValueOrDefault("BootType"), out var v) ? v : null;

    [JsonIgnore] public bool FastStartupEnabled => this["hiberboot"] == "1";

    [JsonIgnore] public bool? SecureBootOn => this["secureboot"] switch { "1" => true, "0" => false, _ => null };

    /// <summary>Win32_DeviceGuard: 2 = VBS 動作中。</summary>
    [JsonIgnore] public bool VbsRunning => this["vbs.status"] == "2";

    public static DateTime? ParseTime(string s) =>
        DateTime.TryParseExact(s, "yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t) ? t : null;

    [JsonIgnore] public DateTime? BootTime => ParseTime(this["os.boot"]);

    /// <summary>起動のころのプロセス (作られた順)。</summary>
    [JsonIgnore]
    public IReadOnlyList<ProcEntry> BootProcesses =>
        this["procs"].Split(';', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Split(','))
            .Where(a => a.Length >= 5 && int.TryParse(a[0], out _) && int.TryParse(a[1], out _))
            .Select(a => new ProcEntry(int.Parse(a[0]), int.Parse(a[1]), a[2], int.TryParse(a[3], out var s) ? s : -1, ParseTime(a[4]) ?? DateTime.MinValue))
            .ToList();

    /// <summary>起動 (LastBootUpTime) からの秒数。</summary>
    public double SecondsAfterBoot(DateTime t) => BootTime is { } b ? (t - b).TotalSeconds : 0;

    /*---------------------------------------------------------------- 数の集計 */

    /// <summary>"Manual:199 Auto:89" → 辞書。</summary>
    public static Dictionary<string, int> Counts(string s)
    {
        var d = new Dictionary<string, int>();
        foreach (var t in s.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var c = t.LastIndexOf(':');
            if (c > 0 && int.TryParse(t[(c + 1)..], out var n)) d[t[..c]] = n;
        }
        return d;
    }

    [JsonIgnore] public IReadOnlyDictionary<string, int> ServiceModes => Counts(this["svc.modes"]);
    [JsonIgnore] public IReadOnlyDictionary<string, int> DriverModes => Counts(this["drv.modes"]);
    [JsonIgnore] public IReadOnlyDictionary<string, int> PnpClasses => Counts(this["pnp.classes"]);
    [JsonIgnore] public IReadOnlyDictionary<string, int> PnpEnumerators => Counts(this["pnp.enums"]);
    [JsonIgnore] public IReadOnlyList<string> BootDrivers => this["drv.boot"].Split(' ', StringSplitOptions.RemoveEmptyEntries);
    public int Int(string key) => int.TryParse(this[key], out var v) ? v : 0;

    [JsonIgnore]
    public IReadOnlyList<PciDevice> Pci =>
        this["pci"].Split(';', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Split('|'))
            .Where(a => a.Length >= 2).Select(a => new PciDevice(a[0].Trim(), a[1].Trim(), a.Length > 2 ? a[2].Trim() : "")).ToList();

    /// <summary>"0-1:System:100MB: " → (番号, 種類, MB, ドライブ文字)。</summary>
    [JsonIgnore]
    public IReadOnlyList<(string No, string Type, int Mb, string Letter)> Partitions =>
        this["partitions"].Split(';', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Split(':'))
            .Where(a => a.Length >= 3).Select(a => (a[0], a[1], int.TryParse(a[2].Replace("MB", ""), out var mb) ? mb : 0, a.Length > 3 ? a[3].Trim() : "")).ToList();

    /// <summary>"sqlservr:60388;System:139/445" → プロセス名ごとのポート。</summary>
    [JsonIgnore]
    public IReadOnlyList<(string Process, string Ports)> Listeners =>
        this["listen"].Split(';', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Split(':', 2)).Where(a => a.Length == 2).Select(a => (a[0], a[1])).ToList();

    [JsonIgnore]
    public IReadOnlyList<SqlService> SqlServices =>
        this["sql.services"].Split(';', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Split('|')).Where(a => a.Length >= 5)
            .Select(a => new SqlService(a[0], a[1], a[2], a[3] == "True", int.TryParse(a[4], out var pid) ? pid : 0)).ToList();

    /// <summary>sqlcmd の結果: 起動時刻・版・エディション・tempdb の作成時刻・接続経路・DB 数。</summary>
    [JsonIgnore] public IReadOnlyList<string> SqlQuery => this["sql.query"].Split(';', StringSplitOptions.RemoveEmptyEntries);

    [JsonIgnore] public DateTime? SqlStart => SqlQuery.Count > 0 ? ParseTime(SqlQuery[0]) : null;
    [JsonIgnore] public DateTime? TempdbCreated => SqlQuery.Count > 3 ? ParseTime(SqlQuery[3]) : null;

    /// <summary>SQL Server の名前付きインスタンスが待ち受けている TCP ポート (動的)。</summary>
    [JsonIgnore]
    public int? SqlPort => this["sql.listen"].Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(a => a[(a.LastIndexOf(':') + 1)..])
        .Select(p => int.TryParse(p, out var v) ? v : (int?)null).FirstOrDefault(p => p is not null);

    /*---------------------------------------------------------------- デバイスツリー */

    /// <summary>名前に keyword を含む、または Class が一致する最初のノードから根までの道。</summary>
    public IReadOnlyList<DeviceNode> PathOf(Func<DeviceNode, bool> pick)
    {
        var i = Tree.FindIndex(n => pick(n));
        return i < 0 ? [] : NativeProbe.PathToRoot(Tree, i);
    }

    [JsonIgnore] public IReadOnlyList<DeviceNode> DiskPath => PathOf(n => n.Class == "DiskDrive");
    [JsonIgnore] public IReadOnlyList<DeviceNode> NetPath => PathOf(n => n.Class == "Net" && n.Enumerator == "PCI");
    [JsonIgnore] public IReadOnlyList<DeviceNode> DisplayPath => PathOf(n => n.Class == "Display");
    [JsonIgnore] public IReadOnlyList<DeviceNode> UsbPath => PathOf(n => n.Class is "MEDIA" or "HIDClass" && n.Enumerator is "USB" or "HID");

    /*---------------------------------------------------------------- 保存 */

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public string ToJson() => JsonSerializer.Serialize(this, Json);

    public static MachineSnapshot FromJson(string json) => JsonSerializer.Deserialize<MachineSnapshot>(json, Json) ?? new MachineSnapshot();

    public static MachineSnapshot Bundled()
    {
        using var s = typeof(MachineSnapshot).Assembly.GetManifestResourceStream("machine-snapshot.json");
        if (s is null) return new MachineSnapshot { IsBundled = true };
        using var r = new StreamReader(s);
        var m = FromJson(r.ReadToEnd());
        m.IsBundled = true;
        return m;
    }

    public static string DefaultPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WinBootQuest", "machine.json");

    public static MachineSnapshot LoadOrBundled(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                var m = FromJson(File.ReadAllText(path));
                if (m.IsComplete) return m;
            }
        }
        catch
        {
            /* 壊れていたら控えで */
        }
        return Bundled();
    }

    public void Save(string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, ToJson());
        }
        catch
        {
            /* 保存できなくても続ける */
        }
    }

    /// <summary>この PC を調べる (PowerShell の診断 + API)。実験は含めない。</summary>
    public static MachineSnapshot Capture(Action<string>? progress = null)
    {
        progress?.Invoke("ファームウェア表とデバイスツリーを読んでいます…");
        var m = new MachineSnapshot
        {
            CapturedAt = DateTime.Now,
            Tree = NativeProbe.DeviceTree(),
            Acpi = [.. NativeProbe.AcpiTables()],
            Smbios = [.. NativeProbe.ParseSmbios(NativeProbe.RawSmbios())],
            Modules = [.. NativeProbe.OwnModules()],
        };
        progress?.Invoke("PowerShell で起動の記録・サービス・SQL Server を調べています… (10〜30 秒)");
        var run = PowerShellRunner.Run(ProbeScript.Probe);
        m.Values = ParseValues(run.Output);
        m.Values["native.fw"] = NativeProbe.FirmwareType();
        return m;
    }

    public static List<string> RunExperiment(ProbeScript.Experiment e)
    {
        var run = PowerShellRunner.Run(e.Script, 60_000);
        var lines = ParseLines(run.Output);
        if (run.TimedOut) lines.Add("error=時間切れ");
        return lines;
    }

    /// <summary>実験の出力から key の値を全部。</summary>
    public static IReadOnlyList<string> All(IReadOnlyList<string> lines, string key) =>
        lines.Where(l => l.StartsWith(key + "=", StringComparison.Ordinal)).Select(l => l[(key.Length + 1)..]).ToList();

    public static string Get(IReadOnlyList<string> lines, string key) => All(lines, key).FirstOrDefault() ?? "";
}

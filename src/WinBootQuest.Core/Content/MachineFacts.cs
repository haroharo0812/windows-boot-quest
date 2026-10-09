using System.Globalization;
using WinBootQuest.Core.Lab;

namespace WinBootQuest.Core.Content;

/// <summary>
/// 台詞の {key} に入れる値。この PC (または控え) の調査結果から作る。
/// 取れなかった項目は「(未取得)」にして、台詞が崩れないようにする。
/// </summary>
public sealed class MachineFacts
{
    public const string Missing = "(未取得)";

    public MachineSnapshot M { get; }

    public MachineFacts(MachineSnapshot m) => M = m;

    private IReadOnlyDictionary<string, string>? _cache;

    public IReadOnlyDictionary<string, string> Placeholders() => _cache ??= Build();

    public string Fill(string text)
    {
        if (!text.Contains('{')) return text;
        foreach (var (k, v) in Placeholders()) text = text.Replace("{" + k + "}", v);
        return text;
    }

    private static string Or(string? s) => string.IsNullOrWhiteSpace(s) ? Missing : s.Trim();

    private static string N(long v) => v.ToString("N0", CultureInfo.InvariantCulture);

    /// <summary>秒を「3 分 4 秒」「2.6 秒」の形に。</summary>
    public static string Span(double sec) =>
        sec >= 60 ? $"{(int)(sec / 60)} 分 {(int)(sec % 60)} 秒" : sec.ToString("0.0", CultureInfo.InvariantCulture) + " 秒";

    private Dictionary<string, string> Build()
    {
        var m = M;
        var d = new Dictionary<string, string>();

        d["cpu"] = Or(m["cpu.name"]);
        d["cores"] = Or(m["cpu.cores"]);
        var mods = m["mem.modules"].Split(';', StringSplitOptions.RemoveEmptyEntries);
        d["mem"] = mods.Length == 0 ? Missing : string.Join(" + ", mods.Select(x => x.Split(':')[0].Replace("@", " ")));
        d["bios"] = m["bios.vendor"].Length == 0 ? Missing : $"{m["bios.vendor"].Replace(", LLC.", "").Replace(" International", "")} {m["bios.version"]}";
        d["smbios"] = Or(m["smbios"]);
        d["smbios.count"] = m.Smbios.Count == 0 ? Missing : m.Smbios.Count.ToString();

        var fw = m.FirmwareTimes;
        d["fw.reset"] = fw.TryGetValue("ResetEndStart", out var r) ? N(r) : Missing;
        d["fw.load"] = fw.TryGetValue("LoadOSImageStart", out var l) ? N(l) : Missing;
        d["fw.ebs"] = fw.TryGetValue("ExitBootServicesEntry", out var e) ? N(e) : Missing;

        d["acpi.count"] = m.Acpi.Count == 0 ? Missing : m.Acpi.Count.ToString();
        d["tpm"] = m.Acpi.Contains("TPM2") || m.Smbios.Any(s => s.Type == 43) ? "あった" : "見つからなかった";
        d["secureboot"] = m.SecureBootOn switch { true => "オン", false => "オフ", _ => "不明" };
        d["vbs"] = m["vbs.status"] switch { "2" => "動いていた", "1" => "有効だが未動作", "0" => "無効", _ => "不明" };

        var parts = m.Partitions;
        d["style"] = m["disk.style"].Contains("GPT") ? "GPT" : m["disk.style"].Contains("MBR") ? "MBR" : Missing;
        d["esp"] = parts.FirstOrDefault(p => p.Type == "System") is { Mb: > 0 } esp ? esp.Mb.ToString() : Missing;
        d["msr"] = parts.FirstOrDefault(p => p.Type == "Reserved") is { Mb: > 0 } msr ? msr.Mb.ToString() : Missing;

        var kb18 = MachineSnapshot.Pairs(m["kb.18"]);
        d["boot.entries"] = kb18.GetValueOrDefault("EntryCount") is { Length: > 0 } en ? en : Missing;
        var opts = m.LoadOptions.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(o => !o.StartsWith("FVEBOOT")).ToList();
        d["loadopts"] = opts.Count == 0 ? Missing : string.Join(" ", opts);
        d["boottype"] = m.BootType switch { 0 => "0x0 (フルブート)", 1 => "0x1 (高速スタートアップ)", 2 => "0x2 (休止からの再開)", { } x => $"0x{x:x}", _ => Missing };
        d["faststartup"] = m["hiberboot"] switch { "1" => "有効", "0" => "無効", _ => "不明" };

        d["pnp.total"] = Or(m["pnp.total"]);
        d["tree.depth"] = m.Tree.Count == 0 ? Missing : m.Tree.Max(t => t.Depth).ToString();
        var disk = m.DiskPath;
        d["disk.chain"] = disk.Count == 0 ? Missing : string.Join(" → ", disk.Take(3).Select(n => n.Name.Length > 0 ? n.Name : n.Enumerator));
        d["disk.model"] = disk.Count > 0 ? disk[0].Name : Missing;
        d["disk.driver"] = disk.Count > 1 && disk[1].Service.Length > 0 ? disk[1].Service : Missing;
        d["pci.count"] = m.Pci.Count == 0 ? Missing : m.Pci.Count.ToString();

        var dm = m.DriverModes;
        d["drv.boot"] = dm.TryGetValue("Boot", out var db) ? db.ToString() : Missing;
        d["drv.system"] = dm.TryGetValue("System", out var ds) ? ds.ToString() : Missing;
        d["drv.running"] = Or(m["drv.running"]);

        var procs = m.BootProcesses;
        string After(string name)
        {
            var p = procs.FirstOrDefault(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            return p is null || m.BootTime is null ? Missing : m.SecondsAfterBoot(p.Created).ToString("0.0", CultureInfo.InvariantCulture);
        }
        d["t.system"] = After("System");
        d["t.smss"] = After("smss.exe");
        d["t.wininit"] = After("wininit.exe");
        d["t.services"] = After("services.exe");
        d["t.explorer"] = After("explorer.exe");
        var csrss = procs.FirstOrDefault(p => p.Name == "csrss.exe");
        d["csrss.ppid"] = csrss is null ? Missing : csrss.ParentPid.ToString();

        var sm = m.ServiceModes;
        d["svc.auto"] = sm.TryGetValue("Auto", out var sa) ? sa.ToString() : Missing;
        d["svc.manual"] = sm.TryGetValue("Manual", out var sman) ? sman.ToString() : Missing;
        d["svc.delayed"] = Or(m["svc.delayed"]);
        d["svc.running"] = Or(m["svc.running"]);
        d["svchost"] = Or(m["svchost"]);

        var dep = m.Experiments.GetValueOrDefault("deps") ?? [];
        string Dep(string svc) => MachineSnapshot.All(dep, "dep").Select(x => x.Split('|')).FirstOrDefault(a => a[0] == svc) is { Length: >= 3 } a && a[2].Length > 0 ? a[2] : Missing;
        d["dep.sql"] = Dep("MSSQL$SQLEXPRESS");
        d["dep.wmi"] = Dep("Winmgmt");

        var q = m.SqlQuery;
        d["sql.ver"] = q.Count > 1 ? q[1] : Missing;
        var main = m.SqlServices.FirstOrDefault(s => s.Name.StartsWith("MSSQL", StringComparison.Ordinal));
        d["sql.mode"] = main is null ? Missing : main.StartMode == "Auto" ? (main.Delayed ? "自動 (遅延開始)" : "自動") : main.StartMode;
        d["sql.after"] = m.SqlStart is { } st && m.BootTime is not null ? Span(m.SecondsAfterBoot(st)) : Missing;
        d["tempdb.after"] = m.TempdbCreated is { } td && m.SqlStart is { } st2 ? $"SQL Server の起動から {Span((td - st2).TotalSeconds)} 後" : Missing;
        d["sql.port"] = m.SqlPort?.ToString() ?? Missing;
        var sqlProc = procs.FirstOrDefault(p => p.Name == "sqlservr.exe");
        var svcs = procs.FirstOrDefault(p => p.Name == "services.exe");
        d["sql.ppid"] = sqlProc is null ? Missing : $"親 PID {sqlProc.ParentPid}" + (svcs is not null && svcs.Pid == sqlProc.ParentPid ? " = services.exe" : "");
        var conn = m.Experiments.GetValueOrDefault("sqlconn") ?? [];
        d["sql.shm"] = MachineSnapshot.Get(conn, "shm") is { Length: > 0 } shm ? shm.Split(',').Last() : Missing;
        d["sql.tcp"] = MachineSnapshot.Get(conn, "tcp") is { Length: > 0 } tcp ? tcp.Split(',').Last() : Missing;

        var wsl = m.Listeners.Where(x => x.Process == "wslrelay").Select(x => x.Ports).FirstOrDefault();
        d["wsl.ports"] = wsl is null ? "(この PC では見つからなかった)" : wsl.Replace("/", "・");

        var mod = m.Modules;
        d["mods.count"] = mod.Count == 0 ? Missing : mod.Count.ToString();
        int Pos(string n) => mod.ToList().FindIndex(x => x.Equals(n, StringComparison.OrdinalIgnoreCase)) + 1;
        d["mods.hostfxr"] = Pos("hostfxr.dll") is > 0 and var hf ? hf.ToString() : Missing;
        d["mods.coreclr"] = Pos("coreclr.dll") is > 0 and var cc ? cc.ToString() : Missing;

        var child = m.Experiments.GetValueOrDefault("child") ?? [];
        d["child.names"] = MachineSnapshot.All(child, "proc").Select(x => x.Split(',')).Where(a => a.Length >= 3).Select(a => a[2]).Distinct() is var names && names.Any() ? string.Join("・", names) : Missing;
        return d;
    }
}

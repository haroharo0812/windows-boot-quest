using System.Runtime.InteropServices;
using System.Text;

namespace WinBootQuest.Core.Lab;

/// <summary>デバイスツリーの 1 ノード (PnP マネージャーが作る devnode)。</summary>
public sealed class DeviceNode
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Service { get; set; } = "";
    public string Class { get; set; } = "";
    public int Depth { get; set; }
    public int Parent { get; set; } = -1;
    public uint Problem { get; set; }

    /// <summary>"PCI\VEN_8086&amp;DEV_54D3…" → "PCI" (列挙したバス)。</summary>
    public string Enumerator => Id.Contains('\\') ? Id[..Id.IndexOf('\\')] : Id;
}

/// <summary>SMBIOS の 1 構造 (種類と、読み取れた文字列)。</summary>
public sealed record SmbiosStructure(int Type, int Handle, IReadOnlyList<string> Strings);

/// <summary>
/// PowerShell を使わず、Windows の API を直接呼んで調べる部分。どれも読むだけで、管理者権限は要らない。
/// ・GetFirmwareType      … UEFI か従来 BIOS か
/// ・EnumSystemFirmwareTables / GetSystemFirmwareTable … ACPI 表の一覧と SMBIOS の生データ
/// ・cfgmgr32 (CM_*)      … PnP マネージャーのデバイスツリー全体
/// </summary>
public static class NativeProbe
{
    /*================================================================ ファームウェア */

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetFirmwareType(out uint type);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint EnumSystemFirmwareTables(uint provider, byte[]? buffer, uint size);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint GetSystemFirmwareTable(uint provider, uint tableId, byte[]? buffer, uint size);

    /// <summary>'ACPI' のような 4 文字を API が使う整数に (ビッグエンディアン)。</summary>
    public static uint Signature(string s) => (uint)(s[0] << 24 | s[1] << 16 | s[2] << 8 | s[3]);

    public static string FirmwareType()
    {
        if (!OperatingSystem.IsWindows()) return "";
        return GetFirmwareType(out var t) ? t switch { 1 => "BIOS", 2 => "UEFI", _ => "不明" } : "";
    }

    /// <summary>ACPI 表の署名一覧 (FACP・APIC・HPET・MCFG・SSDT…)。DSDT は FACP から指されるので一覧には出ない。</summary>
    public static IReadOnlyList<string> AcpiTables()
    {
        if (!OperatingSystem.IsWindows()) return [];
        var provider = Signature("ACPI");
        var size = EnumSystemFirmwareTables(provider, null, 0);
        if (size == 0) return [];
        var buf = new byte[size];
        EnumSystemFirmwareTables(provider, buf, size);
        var list = new List<string>();
        for (var i = 0; i + 4 <= buf.Length; i += 4) list.Add(Encoding.ASCII.GetString(buf, i, 4));
        return list;
    }

    /// <summary>SMBIOS の生データ (先頭 8 バイトはバージョンなどのヘッダー)。</summary>
    public static byte[] RawSmbios()
    {
        if (!OperatingSystem.IsWindows()) return [];
        var provider = Signature("RSMB");
        var size = GetSystemFirmwareTable(provider, 0, null, 0);
        if (size == 0) return [];
        var buf = new byte[size];
        GetSystemFirmwareTable(provider, 0, buf, size);
        return buf;
    }

    /// <summary>
    /// SMBIOS の構造を並べる。各構造は [種類 1][長さ 1][ハンドル 2][本体…] のあとに、
    /// NUL 区切りの文字列が続き、NUL NUL で終わる (DMTF DSP0134)。
    /// </summary>
    public static IReadOnlyList<SmbiosStructure> ParseSmbios(byte[] raw)
    {
        var list = new List<SmbiosStructure>();
        if (raw.Length < 8) return list;
        var len = BitConverter.ToInt32(raw, 4);
        var pos = 8;
        var end = Math.Min(raw.Length, 8 + len);
        while (pos + 4 <= end)
        {
            var type = raw[pos];
            var flen = raw[pos + 1];
            var handle = BitConverter.ToUInt16(raw, pos + 2);
            if (flen < 4) break;
            var s = pos + flen;
            var strings = new List<string>();
            var start = s;
            while (s + 1 < end && !(raw[s] == 0 && raw[s + 1] == 0))
            {
                if (raw[s] == 0)
                {
                    strings.Add(Encoding.ASCII.GetString(raw, start, s - start));
                    start = s + 1;
                }
                s++;
            }
            if (s > start) strings.Add(Encoding.ASCII.GetString(raw, start, s - start));
            list.Add(new SmbiosStructure(type, handle, strings));
            if (type == 127) break;
            pos = s + 2;
        }
        return list;
    }

    public static string SmbiosTypeName(int type) => type switch
    {
        0 => "BIOS 情報",
        1 => "システム情報",
        2 => "ベースボード",
        3 => "筐体",
        4 => "プロセッサー",
        7 => "キャッシュ",
        8 => "ポート",
        9 => "スロット",
        11 => "OEM 文字列",
        16 => "物理メモリ配列",
        17 => "メモリデバイス",
        19 => "メモリ配列の割当",
        32 => "システム起動情報",
        43 => "TPM デバイス",
        127 => "終わり",
        _ => "その他",
    };

    /*================================================================ デバイスツリー (cfgmgr32) */

    private const int CR_SUCCESS = 0;
    private const int CM_DRP_DEVICEDESC = 0x01;
    private const int CM_DRP_SERVICE = 0x05;
    private const int CM_DRP_CLASS = 0x08;
    private const int CM_DRP_FRIENDLYNAME = 0x0D;

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    private static extern int CM_Locate_DevNodeW(out uint devInst, string? deviceId, uint flags);

    [DllImport("cfgmgr32.dll")]
    private static extern int CM_Get_Child(out uint child, uint devInst, uint flags);

    [DllImport("cfgmgr32.dll")]
    private static extern int CM_Get_Sibling(out uint sibling, uint devInst, uint flags);

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    private static extern int CM_Get_Device_IDW(uint devInst, char[] buffer, int len, uint flags);

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    private static extern int CM_Get_DevNode_Registry_PropertyW(uint devInst, int property, out uint regType, byte[]? buffer, ref int len, uint flags);

    [DllImport("cfgmgr32.dll")]
    private static extern int CM_Get_DevNode_Status(out uint status, out uint problem, uint devInst, uint flags);

    private static string DeviceId(uint dn)
    {
        var buf = new char[512];
        return CM_Get_Device_IDW(dn, buf, buf.Length, 0) == CR_SUCCESS ? new string(buf).TrimEnd('\0') : "";
    }

    private static string Prop(uint dn, int prop)
    {
        var len = 0;
        CM_Get_DevNode_Registry_PropertyW(dn, prop, out _, null, ref len, 0);
        if (len <= 0) return "";
        var buf = new byte[len];
        return CM_Get_DevNode_Registry_PropertyW(dn, prop, out _, buf, ref len, 0) == CR_SUCCESS
            ? Encoding.Unicode.GetString(buf).Split('\0')[0]
            : "";
    }

    /// <summary>根 (HTREE\ROOT\0) から深さ優先でツリー全体を読む。</summary>
    public static List<DeviceNode> DeviceTree(int max = 2000)
    {
        var list = new List<DeviceNode>();
        if (!OperatingSystem.IsWindows()) return list;
        if (CM_Locate_DevNodeW(out var root, null, 0) != CR_SUCCESS) return list;

        void Walk(uint dn, int depth, int parent)
        {
            if (list.Count >= max) return;
            CM_Get_DevNode_Status(out _, out var problem, dn, 0);
            var name = Prop(dn, CM_DRP_FRIENDLYNAME);
            if (name.Length == 0) name = Prop(dn, CM_DRP_DEVICEDESC);
            var node = new DeviceNode
            {
                Id = DeviceId(dn),
                Name = name,
                Service = Prop(dn, CM_DRP_SERVICE),
                Class = Prop(dn, CM_DRP_CLASS),
                Depth = depth,
                Parent = parent,
                Problem = problem,
            };
            var me = list.Count;
            list.Add(node);
            if (CM_Get_Child(out var child, dn, 0) != CR_SUCCESS) return;
            do
            {
                Walk(child, depth + 1, me);
            }
            while (CM_Get_Sibling(out child, child, 0) == CR_SUCCESS);
        }

        Walk(root, 0, -1);
        return list;
    }

    /// <summary>あるノードから根までの道 (自分 → 親 → … → 根)。</summary>
    public static IReadOnlyList<DeviceNode> PathToRoot(IReadOnlyList<DeviceNode> tree, int index)
    {
        var path = new List<DeviceNode>();
        for (var i = index; i >= 0 && path.Count < 32; i = tree[i].Parent) path.Add(tree[i]);
        return path;
    }

    /*================================================================ 自分のプロセス */

    /// <summary>この (.NET の) プロセスに読み込まれている DLL・EXE の名前を、読み込まれた順に。</summary>
    public static IReadOnlyList<string> OwnModules()
    {
        try
        {
            using var p = System.Diagnostics.Process.GetCurrentProcess();
            return p.Modules.Cast<System.Diagnostics.ProcessModule>().Select(m => m.ModuleName ?? "").Where(n => n.Length > 0).ToList();
        }
        catch
        {
            return [];
        }
    }
}

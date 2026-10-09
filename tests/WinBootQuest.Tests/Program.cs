using System.Text;
using WinBootQuest.Core.Lab;

namespace WinBootQuest.Tests;

internal static class Program
{
    /// <summary>
    /// dotnet run                       … 全テストを実行
    /// dotnet run -- --filter Lab       … 名前に Lab を含むものだけ
    /// dotnet run -- --capture &lt;ルート&gt; … この PC を調べ (実験も全部)、控え machine-snapshot.json を作り直す
    /// dotnet run -- --make-icon &lt;パス&gt;
    /// </summary>
    [STAThread]
    private static int Main(string[] args)
    {
        var cap = Array.IndexOf(args, "--capture");
        if (cap >= 0 && cap + 1 < args.Length)
        {
            var m = MachineSnapshot.Capture(Console.WriteLine);
            foreach (var e in ProbeScript.Experiments)
            {
                Console.WriteLine($"{e.Title}…");
                m.Experiments[e.Id] = MachineSnapshot.RunExperiment(e);
            }
            Sanitizer.Apply(m);
            m.Note = "作者の PC (Intel N95 / Windows 11) で 2026-10-10 に取った控え。機器の識別子の末尾は伏せてある";
            File.WriteAllText(Path.Combine(args[cap + 1], "src", "WinBootQuest.Core", "Data", "machine-snapshot.json"), m.ToJson(), new UTF8Encoding(false));
            Console.WriteLine($"控え: 値 {m.Values.Count} / デバイス {m.Tree.Count} / ACPI {m.Acpi.Count} / SMBIOS {m.Smbios.Count} / 実験 {m.Experiments.Count}");
            return 0;
        }

        var icon = Array.IndexOf(args, "--make-icon");
        if (icon >= 0 && icon + 1 < args.Length)
        {
            IconMaker.Write(args[icon + 1]);
            Console.WriteLine($"アイコンを書き出しました: {args[icon + 1]}");
            return 0;
        }

        var fi = Array.IndexOf(args, "--filter");
        return TestRunner.Run(fi >= 0 && fi + 1 < args.Length ? args[fi + 1] : null);
    }
}

/// <summary>控えに入れる前に、機器ごとに固有な識別子 (シリアル・MAC 由来の値) を伏せる。</summary>
public static class Sanitizer
{
    /// <summary>"PCI\VEN_10EC&amp;DEV_8168…\01000000684CE00000" → "PCI\VEN_10EC&amp;DEV_8168…\(省略)"。</summary>
    public static string MaskId(string id)
    {
        var last = id.LastIndexOf('\\');
        if (last < 0) return id;
        var tail = id[(last + 1)..];
        var looksSerial = tail.Length >= 8 && tail.Count(char.IsAsciiHexDigit) >= tail.Length - 4;
        return looksSerial ? id[..(last + 1)] + "(省略)" : id;
    }

    public static void Apply(MachineSnapshot m)
    {
        foreach (var n in m.Tree) n.Id = MaskId(n.Id);
        // SMBIOS の 1 (システム)・2 (ボード)・3 (筐体) の文字列にはシリアル番号が入りうるので、先頭 3 つだけ残す
        m.Smbios = m.Smbios.Select(s => s.Type is 1 or 2 or 3 ? s with { Strings = s.Strings.Take(3).ToList() } : s).ToList();
    }
}

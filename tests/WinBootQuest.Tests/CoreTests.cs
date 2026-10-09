using System.Text;
using WinBootQuest.Core.Content;
using WinBootQuest.Core.Game;
using WinBootQuest.Core.Knowledge;
using WinBootQuest.Core.Lab;
using WinBootQuest.Core.Pixel;

namespace WinBootQuest.Tests;

public static class CatalogTests
{
    [Test]
    public static void ステージは1から10まで連番()
    {
        Assert.Equal(10, StageCatalog.All.Count);
        for (var i = 0; i < 10; i++) Assert.Equal(i + 1, StageCatalog.All[i].No);
    }

    [Test]
    public static void 地方は電源から順に進む()
    {
        var phases = StageCatalog.All.Select(s => (int)s.Phase).ToList();
        for (var i = 1; i < phases.Count; i++) Assert.True(phases[i] >= phases[i - 1], $"STAGE {i + 1} の地方が戻っています");
        Assert.Equal(Phase.Hardware, StageCatalog.All[0].Phase);
        Assert.Equal(Phase.Middleware, StageCatalog.All[^1].Phase);
    }

    [Test]
    public static void 各ステージに5コマ以上とクイズ3問と用語がある()
    {
        foreach (var s in StageCatalog.All)
        {
            Assert.True(s.Beats.Count >= 5, $"STAGE {s.No}");
            Assert.Equal(3, s.Quiz.Count);
            Assert.True(s.Terms.Count >= 4, $"STAGE {s.No}");
            Assert.True(s.Terms.All(t => t.Stage == s.No));
        }
        Assert.Equal(57, StageCatalog.All.Sum(s => s.Beats.Count));
    }

    [Test]
    public static void クイズの正解番号と選択肢()
    {
        foreach (var q in StageCatalog.All.SelectMany(s => s.Quiz))
        {
            Assert.True(q.Answer >= 0 && q.Answer < q.Choices.Length, q.Question);
            Assert.Equal(q.Choices.Length, q.Choices.Distinct().Count());
        }
    }

    [Test]
    public static void 用語と場面名は重複しない()
    {
        var words = StageCatalog.All.SelectMany(s => s.Terms).Select(t => t.Word).ToList();
        Assert.Equal(words.Count, words.Distinct().Count());
        var scenes = StageCatalog.All.SelectMany(s => s.Beats).Select(b => b.Scene).ToList();
        Assert.Equal(scenes.Count, scenes.Distinct().Count());
    }

    [Test]
    public static void 話し手は決まった顔ぶれ()
    {
        string[] speakers = ["ピコ", "CPU", "UEFI", "ブートマネージャー", "カーネル", "PnP マネージャー", "SCM", "SQL Server"];
        foreach (var b in StageCatalog.All.SelectMany(s => s.Beats))
            Assert.True(speakers.Contains(b.Speaker), b.Speaker);
    }

    [Test]
    public static void 控えでも空でも差し込みがすべて解決される()
    {
        foreach (var facts in new[] { new MachineFacts(MachineSnapshot.Bundled()), new MachineFacts(new MachineSnapshot()) })
            foreach (var b in StageCatalog.All.SelectMany(s => s.Beats))
            {
                var text = facts.Fill(b.Text);
                Assert.False(text.Contains('{') || text.Contains('}'), text);
            }
    }

    [Test]
    public static void 空の控えでは未取得と出る()
    {
        var f = new MachineFacts(new MachineSnapshot()).Placeholders();
        foreach (var k in new[] { "cpu", "fw.ebs", "sql.ver", "disk.chain", "t.smss" })
            Assert.Equal(MachineFacts.Missing, f[k], k);
    }

    [Test]
    public static void 控えの差し込み値()
    {
        var f = new MachineFacts(MachineSnapshot.Bundled()).Placeholders();
        Assert.Equal("7,675", f["fw.ebs"]);
        Assert.Equal("40", f["fw.reset"]);
        Assert.True(f["cpu"].Contains("N95"), f["cpu"]);
        Assert.True(f["sql.ver"].StartsWith("16.0"), f["sql.ver"]);
        Assert.True(f["disk.chain"].Contains('→'), f["disk.chain"]);
    }

    [Test]
    public static void 秒の書き方()
    {
        Assert.Equal("2.6 秒", MachineFacts.Span(2.62));
        Assert.Equal("3 分 4 秒", MachineFacts.Span(184.9));
    }
}

public static class SnapshotTests
{
    [Test]
    public static void 控えは完全で中身がある()
    {
        var m = MachineSnapshot.Bundled();
        Assert.True(m.IsBundled);
        Assert.True(m.IsComplete, "end=ok がない");
        Assert.True(m.Tree.Count > 50);
        Assert.True(m.Acpi.Contains("FACP"));
        Assert.True(m.Smbios.Any(s => s.Type == 0));
        foreach (var e in ProbeScript.Experiments) Assert.True(m.Experiments.ContainsKey(e.Id), e.Id);
    }

    [Test]
    public static void 控えに機器のシリアルを残さない()
    {
        var m = MachineSnapshot.Bundled();
        foreach (var n in m.Tree)
        {
            var tail = n.Id[(n.Id.LastIndexOf('\\') + 1)..];
            Assert.False(tail.Length >= 12 && tail.All(char.IsAsciiHexDigit), n.Id);
        }
        Assert.True(m.Smbios.Where(s => s.Type is 1 or 2 or 3).All(s => s.Strings.Count <= 3));
        Assert.False(m.ToJson().Contains(Environment.MachineName, StringComparison.OrdinalIgnoreCase) && Environment.MachineName.Length > 3, "PC 名が入っている");
    }

    [Test]
    public static void ファームウェアの時刻と起動オプション()
    {
        var m = new MachineSnapshot();
        m.Values["kb.30"] = "ResetEndStart=40;LoadOSImageStart=6311;ExitBootServicesEntry=7675;Bad=x";
        m.Values["kb.27"] = "BootType=1;LoadOptions= NOEXECUTE=OPTIN  NOVGA";
        Assert.Equal(3, m.FirmwareTimes.Count);
        Assert.Equal(7675L, m.FirmwareTimes["ExitBootServicesEntry"]);
        Assert.Equal(1, m.BootType);
        Assert.Equal("NOEXECUTE=OPTIN  NOVGA", m.LoadOptions);
        Assert.Null(new MachineSnapshot().BootType);
    }

    [Test]
    public static void プロセスとパーティションとSQL()
    {
        var m = new MachineSnapshot();
        m.Values["os.boot"] = "2026-10-09 23:56:10.500";
        m.Values["procs"] = "4,0,System,0,2026-10-09 23:56:13.027;572,4,smss.exe,0,2026-10-09 23:56:13.075;bad";
        m.Values["partitions"] = "0-1:System:100MB: ;0-3:Basic:487268MB:C";
        m.Values["sql.query"] = "2026-10-09 23:59:14.703;16.0.1200.5;Express Edition (64-bit);2026-10-09 23:59:16.620;Shared memory/NTLM;33";
        m.Values["sql.listen"] = ":::60388 0.0.0.0:60388";
        m.Values["sql.services"] = "MSSQL$SQLEXPRESS|Running|Auto|True|7884;bad";
        Assert.Equal(2, m.BootProcesses.Count);
        Assert.Equal(4, m.BootProcesses[1].ParentPid);
        Assert.True(Math.Abs(m.SecondsAfterBoot(m.BootProcesses[1].Created) - 2.575) < 0.001);
        Assert.Equal(2, m.Partitions.Count);
        Assert.Equal(487268, m.Partitions[1].Mb);
        Assert.Equal("C", m.Partitions[1].Letter);
        Assert.Equal(60388, m.SqlPort);
        Assert.True(m.TempdbCreated > m.SqlStart);
        Assert.True(m.SqlServices.Single().Delayed);
        Assert.Equal(7884, m.SqlServices[0].Pid);
    }

    [Test]
    public static void 数の集計とPCI()
    {
        Assert.Equal(199, MachineSnapshot.Counts("Manual:199 Auto:89 x:y")["Manual"]);
        Assert.Equal(2, MachineSnapshot.Counts("Manual:199 Auto:89 x:y").Count);
        var m = new MachineSnapshot();
        m.Values["pci"] = "SATA AHCI|VEN_8086&DEV_54D3&SUBSYS_72708086&REV_00|storahci;壊れた";
        Assert.Equal("8086", m.Pci.Single().Vendor);
        Assert.Equal("54D3", m.Pci[0].Device);
        Assert.Equal("Intel", BootFacts.VendorOf("8086"));
        Assert.Equal("?", BootFacts.VendorOf("FFFF"));
    }

    [Test]
    public static void 出力の読み取り()
    {
        var v = MachineSnapshot.ParseValues("a=1\r\nb = x=y\nno equal\nbad key=1\n=v\n");
        Assert.Equal("1", v["a"]);
        Assert.Equal("x=y", v["b"]);
        Assert.Equal(2, v.Count);
        Assert.Equal(2, MachineSnapshot.ParseLines("x=1\nnoise\ny=2").Count);
        Assert.Equal("v", MachineSnapshot.Pairs("k=v;k=w;z")["k"]);
        var lines = new List<string> { "proc=1", "proc=2", "exited=True" };
        Assert.Equal(2, MachineSnapshot.All(lines, "proc").Count);
        Assert.Equal("True", MachineSnapshot.Get(lines, "exited"));
        Assert.Equal("", MachineSnapshot.Get(lines, "none"));
    }

    [Test]
    public static void デバイスの道は根まで()
    {
        var m = new MachineSnapshot();
        m.Tree.Add(new DeviceNode { Id = "HTREE\\ROOT\\0", Depth = 0 });
        m.Tree.Add(new DeviceNode { Id = "ACPI_HAL\\PNP0C08\\0", Depth = 1, Parent = 0 });
        m.Tree.Add(new DeviceNode { Id = "PCI\\VEN_8086&DEV_54D3\\3&1", Depth = 2, Parent = 1, Service = "storahci" });
        m.Tree.Add(new DeviceNode { Id = "SCSI\\Disk\\4&1", Depth = 3, Parent = 2, Class = "DiskDrive", Service = "disk" });
        var path = m.DiskPath;
        Assert.Equal(4, path.Count);
        Assert.Equal("disk", path[0].Service);
        Assert.Equal("PCI", path[1].Enumerator);
        Assert.Equal("HTREE", path[^1].Enumerator);
        Assert.Equal(0, m.NetPath.Count);
    }

    [Test]
    public static void 保存して読み戻せる()
    {
        var path = Path.Combine(Path.GetTempPath(), $"wbq_{Guid.NewGuid():N}.json");
        var m = MachineSnapshot.Bundled();
        m.Save(path);
        var back = MachineSnapshot.LoadOrBundled(path);
        File.Delete(path);
        Assert.False(back.IsBundled);
        Assert.Equal(m.Values.Count, back.Values.Count);
        Assert.Equal(m.Tree.Count, back.Tree.Count);
        Assert.Equal(m.Experiments.Count, back.Experiments.Count);
        Assert.True(MachineSnapshot.LoadOrBundled(path + ".none").IsBundled);
    }

    [Test]
    public static void 伏せ字()
    {
        Assert.Equal("PCI\\VEN_10EC&DEV_8168\\(省略)", Sanitizer.MaskId("PCI\\VEN_10EC&DEV_8168\\01000000684CE00000"));
        Assert.Equal("ROOT\\vdrvroot\\0000", Sanitizer.MaskId("ROOT\\vdrvroot\\0000"));
        Assert.Equal("ROOT", Sanitizer.MaskId("ROOT"));
    }
}

public static class NativeParseTests
{
    private static byte[] Smbios(params (byte Type, ushort Handle, string[] Strings)[] items)
    {
        var body = new List<byte>();
        foreach (var (type, handle, strings) in items)
        {
            body.AddRange([type, 4, (byte)handle, (byte)(handle >> 8)]);
            if (strings.Length == 0) body.AddRange([0, 0]);
            else
            {
                foreach (var s in strings) { body.AddRange(Encoding.ASCII.GetBytes(s)); body.Add(0); }
                body.Add(0);
            }
        }
        var head = new byte[8];
        head[1] = 3;
        head[2] = 5;
        BitConverter.GetBytes(body.Count).CopyTo(head, 4);
        return [.. head, .. body];
    }

    [Test]
    public static void SMBIOSの生データを分解する()
    {
        var raw = Smbios((0, 0, ["AMI", "5.27"]), (4, 0x41, ["U3E1"]), (32, 0x50, []), (127, 0xFFFF, []));
        var list = NativeProbe.ParseSmbios(raw);
        Assert.Equal(4, list.Count);
        Assert.Equal("5.27", list[0].Strings[1]);
        Assert.Equal(0x41, list[1].Handle);
        Assert.Equal(0, list[2].Strings.Count);
        Assert.Equal(127, list[^1].Type);
        Assert.Equal(0, NativeProbe.ParseSmbios([1, 2, 3]).Count);
        Assert.True(NativeProbe.SmbiosTypeName(0).Length > 0);
    }

    [Test]
    public static void 表の名前を整数に()
    {
        Assert.Equal(0x41435049u, NativeProbe.Signature("ACPI"));
        Assert.Equal(0x52534D42u, NativeProbe.Signature("RSMB"));
    }
}

public static class KnowledgeTests
{
    [Test]
    public static void 起動の種類は0から4()
    {
        Assert.Equal(5, BootFacts.StartTypes.Count);
        for (var i = 0; i < 5; i++) Assert.Equal(i, BootFacts.StartTypes[i].Value);
    }

    [Test]
    public static void UEFIの段階とPCR()
    {
        Assert.Equal("SEC", BootFacts.UefiPhases[0].Name);
        Assert.True(BootFacts.UefiPhases.Any(p => p.Name == "DXE"));
        Assert.True(BootFacts.Pcrs.Any(p => p.Pcr == 7));
    }

    [Test]
    public static void セキュアブート証明書の期限は2026年()
    {
        Assert.True(BootFacts.SecureBootCerts.Count >= 3);
        Assert.True(BootFacts.SecureBootCerts.All(c => c.Expires.Year == 2026), "期限");
        Assert.True(BootFacts.SecureBootCerts.All(c => c.Replacement.Contains("2023")), "後継");
    }

    [Test]
    public static void ACPI表の意味()
    {
        foreach (var t in new[] { "FACP", "DSDT", "APIC", "MCFG", "FPDT", "TPM2" })
            Assert.True(BootFacts.AcpiTables.ContainsKey(t), t);
    }

    [Test]
    public static void 診断スクリプトは読むだけ()
    {
        string[] bad = ["Set-", "Remove-", "New-Item", "Stop-", "Restart-", "Disable-", "Enable-", "Clear-", "reg add", "bcdedit /set", "Format-"];
        foreach (var b in bad) Assert.False(ProbeScript.Probe.Contains(b, StringComparison.OrdinalIgnoreCase), b);
        foreach (var e in ProbeScript.Experiments)
            foreach (var b in bad) Assert.False(e.Script.Contains(b, StringComparison.OrdinalIgnoreCase), $"{e.Id}: {b}");
        Assert.True(ProbeScript.Probe.TrimEnd().EndsWith("P end ok") || ProbeScript.Probe.Contains("P end ok"));
    }

    [Test]
    public static void PowerShellへの渡し方はUTF16のBase64()
    {
        var enc = PowerShellRunner.Encode("Write-Output 'あ'");
        Assert.Equal("Write-Output 'あ'", Encoding.Unicode.GetString(Convert.FromBase64String(enc)));
    }
}

public static class ProgressTests
{
    [Test]
    public static void 採点と星と解放()
    {
        Assert.Equal(450, GameProgress.Score([1, 1, 1]));
        Assert.Equal(3, GameProgress.Stars(3, 3));
        var p = new GameProgress();
        Assert.False(p.IsUnlocked(2));
        p.Record(1, 300, 2);
        Assert.True(p.IsUnlocked(2));
        Assert.Equal(300, p.TotalScore);
    }

    [Test]
    public static void ドット絵はすべて読める()
    {
        foreach (var name in new[] { "robot", "pc", "chip", "disk", "shield", "psu", "bolt", "rom", "key", "app", "db", "penguin" })
            Assert.True(SpriteBank.All.ContainsKey(name), name);
        foreach (var s in SpriteBank.All.Values)
            Assert.True(s.Pixels.Any(p => p >= 0), s.Name);
    }
}

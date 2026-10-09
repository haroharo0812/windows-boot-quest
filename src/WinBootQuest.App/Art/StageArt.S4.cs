using WinBootQuest.App.Engine;
using WinBootQuest.Core.Knowledge;
using WinBootQuest.Core.Lab;
using static WinBootQuest.Core.Pixel.Palette;

namespace WinBootQuest.App.Art;

/// <summary>ステージ 4〜6: ローダー・デバイスの木・I/O。</summary>
public static partial class StageArt
{
    /*================================================================ ステージ 4 */

    private static void W4Esp(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var parts = x.M.Partitions;
        c.Text($"ディスク 0 のパーティション ({x.P("style")})", 8, 18, Yellow, FontSize.Small);
        if (parts.Count == 0) { c.TextCenter("(未取得)", 192, 70, Orange); return; }
        // 小さいものも見えるように、対数で幅を決める
        var weights = parts.Select(p => Math.Log10(Math.Max(10, p.Mb))).ToList();
        var total = weights.Sum();
        var px = 10;
        for (var i = 0; i < parts.Count; i++)
        {
            var w = (int)(364 * weights[i] / total);
            var (no, type, mb, letter) = parts[i];
            var col = type switch { "System" => Green, "Reserved" => Slate, "Recovery" => Orange, _ => Sky };
            var g = Ease(P(t, i * 0.3, 0.5));
            c.Fill(px, 40, Math.Max(1, (int)(w * g) - 2), 40, col);
            c.Rect(px, 40, Math.Max(1, w - 2), 40, Black);
            if (g >= 1)
            {
                var label = type switch { "System" => "ESP", "Reserved" => "MSR", "Recovery" => "回復", _ => "Windows " + letter };
                c.Text(label, px + 3, 44, Black, FontSize.Small);
                c.Text(mb >= 1024 ? $"{mb / 1024}GB" : $"{mb}MB", px + 3, 58, Black, FontSize.Small);
            }
            px += w;
        }
        c.Text("ESP = FAT32 (UEFI が読める)、MSR = Microsoft 予約、回復 = 回復環境", 10, 90, White, FontSize.Small);
        c.Text("※ 幅は対数 (小さいパーティションも見えるように)", 10, 104, Slate, FontSize.Small);
        Tag(c, "実測", 342, 124, true);
    }

    private static void W4Bootmgr(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Sprite("file", 20, 40, 3);
        c.Text("bootmgfw.efi", 10, 76, Sky, FontSize.Small);
        c.Arrow(54, 54, 120, 54, Yellow, 2, -(int)(t * 8));
        c.Window(124, 26, 150, 66, Black, Sky);
        c.Text("BCD (起動構成データ)", 132, 32, Sky, FontSize.Small);
        c.Text("{bootmgr}  timeout", 132, 46, White, FontSize.Small);
        c.Text("{current}  winload.efi", 132, 58, Yellow, FontSize.Small);
        c.Text("          ntoskrnl ...", 132, 70, Silver, FontSize.Small);
        c.Window(286, 30, 92, 54, Black, Green);
        c.Text($"選択肢 {x.P("boot.entries")} 個", 292, 38, White, FontSize.Small);
        c.Text($"待ち {x.V("kb.32").Replace("BitlockerUserInputTime=", "")} ms", 292, 52, White, FontSize.Small);
        Tag(c, "実測", 292, 68, true);
        c.Text("選択肢が 1 つなのでメニューを出さずに進む", 20, 110, White, FontSize.Small);
    }

    private static void W4Winload(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        Block(c, 10, 24, 90, 18, "winload.efi", Sky);
        c.Sprite("ram", 160, 100, 6);
        c.Text("メモリ", 230, 92, White, FontSize.Small);
        var items = new List<string> { "ntoskrnl.exe", "SYSTEM ハイブ" };
        items.AddRange(x.M.BootDrivers.Take(14));
        for (var i = 0; i < items.Count; i++)
        {
            var p = Ease(P(t, 0.2 + i * 0.18, 0.5));
            var tx = 110 + (i % 4) * 68;
            var ty = 26 + (i / 4) * 16;
            var px = L(30, tx, p);
            var py = L(42, ty, p);
            Block(c, px, py, 64, 12, items[i], i == 0 ? Yellow : i == 1 ? Orange : Green);
        }
        c.Text($"開始の種類 0 (BOOT_START) のドライバー: この PC で {x.M.BootDrivers.Count} 個動作中", 10, 132, White, FontSize.Small);
    }

    private static void W4Options(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Text("起動オプション (Kernel-Boot 27)", 8, 18, Yellow, FontSize.Small);
        var opts = x.M.LoadOptions.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(o => !o.StartsWith("FVEBOOT")).ToList();
        var px = 10;
        var py = 34;
        foreach (var (o, i) in opts.Select((o, i) => (o, i)))
        {
            if (t < i * 0.3) break;
            var w = PixelCanvas.Measure(o, FontSize.Small) + 8;
            if (px + w > 374) { px = 10; py += 16; }
            Block(c, px, py, w, 13, o, o.StartsWith("HYPERVISOR") ? Yellow : Sky);
            px += w + 4;
        }
        if (opts.Count == 0) c.Text("(未取得)", 10, 34, Orange);
        // ハイパーバイザーの上にカーネル
        var up = Ease(P(t, 1.5, 1));
        Block(c, 120, L(118, 100, up), 150, 16, "Windows カーネル", Yellow);
        Block(c, 274, L(118, 100, up), 96, 16, "VBS の安全な世界", Green);
        Block(c, 120, 118, 150, 16, "ハイパーバイザー", Lavender);
        Tag(c, "実測", 342, 18, true);
    }

    private static void W4Ebs(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var k = Loop(t, 6);
        var gone = k > 2.5;
        Block(c, 20, 30, 160, 30, gone ? "" : "Boot Services (起動サービス)", gone ? Navy : Green);
        if (gone) { c.Dither(20, 30, 160, 30, Slate, 1); c.Text("消えた", 76, 40, Slate); }
        Block(c, 20, 66, 160, 22, "Runtime Services (残る)", Sky);
        Block(c, 220, 30, 150, 58, "", gone ? Yellow : Slate);
        c.TextCenter(gone ? "OS (カーネル) の時間" : "ローダーが準備中", 295, 52, Black);
        if (k > 2 && k < 2.6) c.Label("ExitBootServices()", 150, 96, White, Red);
        c.Text($"この PC では {x.P("fw.ebs")} ms の時点 (FPDT)", 20, 120, White, FontSize.Small);
        Tag(c, "実測", 342, 120, true);
    }

    private static void W4Fast(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Window(8, 22, 180, 74, Black, Orange);
        c.Text("シャットダウン (高速起動が有効)", 14, 28, Orange, FontSize.Small);
        Chain(c, [("ログオフ", Sky), ("カーネルを休止", Orange)], 14, 46, 80, 6, t, 0.5);
        c.Sprite("disk", 60, 70, 1);
        c.Text("hiberfil.sys", 76, 72, White, FontSize.Small);
        c.Window(196, 22, 180, 74, Black, Green);
        c.Text("再起動", 202, 28, Green, FontSize.Small);
        Chain(c, [("全部終了", Sky), ("フルブート", Green)], 202, 46, 80, 6, t - 1, 0.5);
        c.Text($"この PC: 高速スタートアップ {x.P("faststartup")} / 今回の起動 {x.P("boottype")}", 8, 108, White, FontSize.Small);
        c.Text("※ BootType の意味 (0/1/2) は Microsoft の文書ではなく有志の資料による", 8, 122, Slate, FontSize.Small);
    }

    /*================================================================ ステージ 5 */

    private static void W5Kernel(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        Block(c, 140, 24, 104, 22, "ntoskrnl.exe", Yellow, Black, Black, FontSize.Normal);
        c.Sprite("shield", 40, 30, 3);
        c.Text("ELAM", 40, 66, Pink, FontSize.Small);
        var drv = x.M.BootDrivers.Take(16).ToList();
        for (var i = 0; i < drv.Count; i++)
        {
            var bx = 110 + (i % 4) * 68;
            var by = 60 + (i / 4) * 18;
            var ok = t > 0.5 + i * 0.15;
            Block(c, bx, by, 62, 13, drv[i], ok ? Green : Slate);
            if (ok && i == (int)(t / 0.15) % Math.Max(1, drv.Count)) c.Line(80, 50, bx, by + 6, Pink, 2);
        }
        c.Text("先に起きて、ほかの起動ドライバーを確かめる", 20, 134, White, FontSize.Small);
    }

    private static void W5Pnp(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var tree = x.M.Tree;
        if (tree.Count == 0) { c.TextCenter("(未取得)", 192, 70, Orange); return; }
        var shown = Math.Min(tree.Count, (int)(t / 0.06) + 1);
        // 深さで段、出てきた順で横に並べる
        var perDepth = new Dictionary<int, int>();
        var pos = new Dictionary<int, (int X, int Y)>();
        for (var i = 0; i < shown; i++)
        {
            var n = tree[i];
            var k = perDepth.GetValueOrDefault(n.Depth);
            perDepth[n.Depth] = k + 1;
            var px = 6 + (k % 46) * 8;
            var py = 22 + n.Depth * 14;
            pos[i] = (px, py);
            if (n.Parent >= 0 && pos.TryGetValue(n.Parent, out var pp)) c.Line(pp.X + 2, pp.Y + 4, px + 2, py, Slate);
            var col = n.Enumerator switch { "ROOT" or "HTREE" => White, "ACPI" or "ACPI_HAL" => Green, "PCI" => Yellow, "USB" or "USBSTOR" => Orange, "SWD" => Lavender, _ => Sky };
            c.Fill(px, py, 5, 5, col);
        }
        c.Label("白 ROOT  緑 ACPI  黄 PCI  橙 USB  紫 ソフト", 8, 132, Black, Silver);
        c.Text($"{shown}/{tree.Count}", 340, 18, White, FontSize.Small);
    }

    private static void PathRow(PixelCanvas c, IReadOnlyList<DeviceNode> path, int y, string label)
    {
        c.Text(label, 6, y + 2, Yellow, FontSize.Small);
        var nodes = path.Where(n => n.Enumerator != "HTREE").Take(5).ToList();
        for (var i = 0; i < nodes.Count; i++)
        {
            var bx = 50 + i * 66;
            var n = nodes[i];
            var col = n.Enumerator switch { "PCI" => Yellow, "ACPI" or "ACPI_HAL" => Green, "USB" => Orange, "ROOT" => White, _ => Sky };
            Block(c, bx, y, 62, 12, n.Name.Length > 0 ? n.Name : n.Enumerator, col);
            c.Text(Short(n.Service, 11), bx + 2, y + 13, Silver, FontSize.Small);
            if (i < nodes.Count - 1) c.Arrow(bx + 62, y + 6, bx + 65, y + 6, White);
        }
        if (nodes.Count == 0) c.Text("(見つからなかった)", 50, y, Slate, FontSize.Small);
    }

    private static void W5Tree(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Text("機器 ← 親 ← 親 … (下の灰色の字はドライバー)", 6, 18, White, FontSize.Small);
        PathRow(c, x.M.DiskPath, 32, "ディスク");
        if (t > 0.6) PathRow(c, x.M.NetPath, 60, "ネット");
        if (t > 1.2) PathRow(c, x.M.DisplayPath, 88, "画面");
        if (t > 1.8) PathRow(c, x.M.UsbPath, 116, "USB");
        Tag(c, "実測", 342, 18, true);
    }

    private static void W5Pci(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var pci = x.M.Pci;
        c.Text($"PCI デバイス {pci.Count} 個 (VEN = メーカー番号)", 8, 18, Yellow, FontSize.Small);
        for (var i = 0; i < pci.Count && i < 10; i++)
        {
            if (t < i * 0.15) break;
            var y = 32 + i * 10;
            var d = pci[i];
            var ven = BootFacts.VendorOf(d.Vendor);
            c.Text($"{d.Vendor}:{d.Device}", 8, y, ven == "Intel" ? Sky : Orange, FontSize.Small);
            c.Text(Short(ven, 8), 60, y, Silver, FontSize.Small);
            c.Text(Short(d.Name, 32), 110, y, White, FontSize.Small);
            c.Text(Short(d.Service, 10), 330, y, Green, FontSize.Small);
        }
        Tag(c, "実測", 342, 18, true);
    }

    private static void W5Stack(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var disk = x.M.DiskPath;
        var fdo = disk.Count > 0 && disk[0].Service.Length > 0 ? disk[0].Service : "disk";
        var bus = disk.Count > 1 && disk[1].Service.Length > 0 ? disk[1].Service : "storahci";
        c.Text("ディスク 1 台のデバイススタック (下が PDO)", 8, 18, Yellow, FontSize.Small);
        (string Text, int Color)[] layers =
        [
            ("上位フィルター (あれば)", Lavender),
            ($"FDO: 機能ドライバー {fdo}.sys", Yellow),
            ("下位フィルター (あれば)", Lavender),
            ($"PDO: バスドライバー {bus} が作る", Green),
        ];
        for (var i = 0; i < layers.Length; i++)
        {
            var p = Ease(P(t, (3 - i) * 0.4, 0.5));
            if (p <= 0) continue;
            Block(c, 60, L(124, 34 + i * 24, p), 200, 20, layers[i].Text, layers[i].Color);
        }
        c.Arrow(280, 40, 280, 120, White, 2, -(int)(t * 8));
        c.Text("IRP は上から下へ", 286, 76, White, FontSize.Small);
        Tag(c, "ドライバー名は実測", 270, 128, true);
    }

    private static void W5Start(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var dm = x.M.DriverModes;
        var types = BootFacts.StartTypes;
        string[] keys = ["Boot", "System", "Auto", "Manual", "Disabled"];
        var max = Math.Max(1, dm.Values.DefaultIfEmpty(1).Max());
        for (var i = 0; i < types.Count; i++)
        {
            var y = 24 + i * 22;
            var n = dm.GetValueOrDefault(keys[i]);
            c.Text($"{types[i].Value} {types[i].Name}", 8, y, Yellow, FontSize.Small);
            c.Text(types[i].Who, 8, y + 10, Silver, FontSize.Small);
            c.Fill(210, y + 2, (int)(130 * n / (double)max * Ease(P(t, 0.2 + i * 0.2, 0.6))), 10, i == 0 ? Orange : Sky);
            c.Text(n.ToString(), 346, y + 2, White, FontSize.Small);
        }
        c.Text($"動作中のドライバー {x.V("drv.running")} 個 (Win32_SystemDriver)", 8, 134, Green, FontSize.Small);
    }

    /*================================================================ ステージ 6 */

    private static void Path6(PixelCanvas c, double t, IReadOnlyList<(string Text, int Color)> layers, int x0, int y0, int w, int h, bool up = false)
    {
        Stack(c, layers, x0, y0, w, h, 2);
        var k = Loop(t, layers.Count * 0.4 + 1) / (layers.Count * 0.4 + 1);
        var idx = (int)(k * layers.Count);
        if (up) idx = layers.Count - 1 - idx;
        idx = Math.Clamp(idx, 0, layers.Count - 1);
        c.Rect(x0 - 2, y0 + idx * (h + 2) - 1, w + 4, h + 2, White);
        c.Fill(x0 + w + 6, y0 + idx * (h + 2) + h / 2 - 2, 5, 5, Yellow);
    }

    private static void W6Read(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        Path6(c, t, [("アプリ: ReadFile()", Green), ("KernelBase.dll", Sky), ("ntdll.dll: NtReadFile", Sky), ("syscall 命令", Orange), ("I/O マネージャー: IRP を作る", Yellow), ("…ファイルシステムへ", Slate)], 40, 20, 200, 16);
        c.Text("ユーザーモード", 260, 30, Green, FontSize.Small);
        c.Fill(250, 80, 120, 1, Orange);
        c.Text("カーネルモード", 260, 90, Yellow, FontSize.Small);
    }

    private static void W6Filter(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        Path6(c, t, [("I/O マネージャー (IRP)", Yellow), ("フィルターマネージャー", Lavender), ("  WdFilter (ウイルス対策の高度帯)", Pink), ("NTFS", Sky), ("volmgr / partmgr", Sky), ("disk.sys", Sky), ("ストレージのドライバー", Green)], 40, 18, 230, 15);
        c.Text("高度 320000-329999", 280, 52, Pink, FontSize.Small);
        c.Text("= ウイルス対策", 280, 64, Pink, FontSize.Small);
    }

    private static void W6Disk(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var path = x.M.DiskPath.Where(n => n.Enumerator != "HTREE").ToList();
        c.Text("この PC のディスクの道 (上が機器、下へ向かって根)", 8, 18, Yellow, FontSize.Small);
        for (var i = 0; i < path.Count && i < 6; i++)
        {
            var y = 32 + i * 18;
            if (t < i * 0.3) break;
            var n = path[i];
            Block(c, 20, y, 200, 15, n.Name.Length > 0 ? n.Name : n.Id, i == 0 ? Orange : i == 1 ? Green : Sky);
            c.Text($"[{n.Enumerator}]", 226, y + 3, Silver, FontSize.Small);
            c.Text(n.Service, 290, y + 3, Yellow, FontSize.Small);
        }
        c.Text($"モデル {x.P("disk.model")} / 接続 {x.V("disk.style")}", 8, 126, White, FontSize.Small);
        Tag(c, "実測", 342, 18, true);
    }

    private static void W6Irq(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Sprite("disk", 20, 90, 3);
        var k = Loop(t, 5);
        Chain(c, [("機器: 読めた", Orange), ("MSI (書き込みで通知)", Yellow), ("ISR", Pink), ("DPC", Lavender), ("IoCompleteRequest", Green)], 6, 30, 70, 6, k, 0.6);
        if (k > 3.2) { c.Arrow(340, 54, 340, 22, Green); c.Text("IRP が上へ戻る → アプリへ結果", 160, 70, Green, FontSize.Small); }
        c.Text("ISR は短く、重い処理は DPC へ回す", 80, 120, White, FontSize.Small);
    }

    private static void W6Dma(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Sprite("disk", 20, 50, 3);
        c.Sprite("ram", 270, 50, 5);
        c.Sprite("chip", 150, 100, 2);
        c.Text("CPU は別の仕事", 140, 126, Silver, FontSize.Small);
        var hasDmar = x.M.Acpi.Contains("DMAR") || x.M.Acpi.Contains("IVRS");
        c.Fill(190, 40, 8, 40, hasDmar ? Lavender : Slate);
        c.Text("IOMMU", 176, 30, hasDmar ? Lavender : Slate, FontSize.Small);
        for (var i = 0; i < 6; i++)
        {
            var p = Loop(t + i * 0.25, 1.5) / 1.5;
            Packet(c, 60, 64, 266, 64, p, Sky, 4);
        }
        c.Text(hasDmar ? "この PC の ACPI に DMAR 表あり" : "IOMMU の表は見つからなかった", 220, 100, hasDmar ? Green : Orange, FontSize.Small);
    }
}

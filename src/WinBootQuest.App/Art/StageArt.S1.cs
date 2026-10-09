using WinBootQuest.App.Engine;
using WinBootQuest.Core.Knowledge;
using WinBootQuest.Core.Lab;
using static WinBootQuest.Core.Pixel.Palette;

namespace WinBootQuest.App.Art;

/// <summary>ステージ 1〜3: 電源・ファームウェア・鍵と信頼。</summary>
public static partial class StageArt
{
    /*================================================================ ステージ 1 */

    private static void Mainboard(PixelCanvas c, int x, int y, bool on)
    {
        c.Fill(x, y, 150, 90, Forest);
        c.Rect(x, y, 150, 90, Black);
        c.Sprite("chip", x + 60, y + 20, 3);
        c.Sprite("ram", x + 10, y + 70, 2);
        c.Sprite("rom", x + 110, y + 64, 2);
        c.Text("CPU", x + 70, y + 8, on ? Yellow : Slate, FontSize.Small);
        c.Text("ROM", x + 116, y + 52, Silver, FontSize.Small);
    }

    private static void W1Standby(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Fill(6, 60, 10, 22, Silver);
        c.Line(16, 70, 40, 70, Silver);
        c.Sprite("psu", 40, 52, 4);
        c.Text("電源ユニット", 42, 90, White, FontSize.Small);
        Mainboard(c, 190, 30, false);
        // +5VSB だけが流れている
        c.Line(88, 66, 190, 66, Orange, 3, -(int)(t * 10));
        Packet(c, 90, 66, 188, 66, Loop(t, 1.5) / 1.5, Orange, 3);
        c.Label("+5VSB (待機中もずっと)", 92, 52, Black, Orange);
        c.Circle(260, 122, 6, Red, true);
        c.Text("電源ボタン", 270, 118, White, FontSize.Small);
        Pico(c, 120, 92, t);
    }

    private static void W1PsOn(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Sprite("psu", 20, 40, 4);
        Mainboard(c, 220, 30, t > 2);
        var pressed = t > 0.8;
        c.Circle(290, 134, 6, pressed ? Green : Red, true);
        c.Text(pressed ? "押した!" : "電源ボタン", 300, 130, White, FontSize.Small);
        // PS_ON#: High → Low
        c.Text("PS_ON#", 80, 22, Yellow, FontSize.Small);
        var lowX = pressed ? 150 : 210;
        c.Line(110, 30, lowX, 30, Yellow);
        if (pressed) { c.Line(lowX, 30, lowX, 40, Yellow); c.Line(lowX, 40, 210, 40, Yellow); }
        (string Name, int Color)[] rails = [("+12V", Red), ("+5V", Orange), ("+3.3V", Sky)];
        for (var i = 0; i < rails.Length; i++)
        {
            var y = 70 + i * 16;
            var p = P(t, 1.2 + i * 0.15, 0.6);
            c.Text(rails[i].Name, 90, y, rails[i].Color, FontSize.Small);
            c.Bar(130, y + 2, 80, 6, p, rails[i].Color);
        }
    }

    private static void W1PwrOk(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Text("タイミング図 (Intel ATX 3 電源設計ガイド)", 8, 18, Yellow, FontSize.Small);
        var cursor = 60 + (int)(Loop(t, 5) / 5 * 310);
        (string Name, int Rise, int Color)[] sig = [("PS_ON#", -1, Yellow), ("+12V", 110, Red), ("+5V", 112, Orange), ("+3.3V", 114, Sky), ("PWR_OK", 230, Green)];
        for (var i = 0; i < sig.Length; i++)
        {
            var y = 40 + i * 18;
            c.Text(sig[i].Name, 6, y, sig[i].Color, FontSize.Small);
            if (sig[i].Rise < 0)
            {
                c.Line(60, y, 90, y, sig[i].Color);
                c.Line(90, y, 90, y + 8, sig[i].Color);
                c.Line(90, y + 8, Math.Min(cursor, 370), y + 8, sig[i].Color);
            }
            else
            {
                c.Line(60, y + 8, Math.Min(cursor, sig[i].Rise), y + 8, sig[i].Color);
                if (cursor > sig[i].Rise)
                {
                    c.Line(sig[i].Rise, y + 8, sig[i].Rise + 4, y, sig[i].Color);
                    c.Line(sig[i].Rise + 4, y, Math.Min(cursor, 370), y, sig[i].Color);
                }
            }
        }
        c.Fill(cursor, 34, 1, 92, White);
        c.Line(116, 128, 230, 128, White);
        c.Label("T3: 100〜250 ミリ秒 (必須)", 120, 130, Black, Green);
    }

    private static void W1Reset(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        // メモリ地図 (下 0 〜 上 4GB)
        c.Fill(30, 22, 70, 116, Slate);
        c.Rect(30, 22, 70, 116, Black);
        c.Fill(31, 23, 68, 18, Orange);
        c.TextCenter("ファーム (ROM)", 65, 27, Black, FontSize.Small);
        c.Text("4GB", 4, 22, Silver, FontSize.Small);
        c.Text("0", 18, 128, Silver, FontSize.Small);
        c.Arrow(140, 26, 102, 26, Yellow);
        c.Label("0xFFFFFFF0 ← 最初の命令", 142, 21, Black, Yellow);
        c.Sprite("chip", 180, 60, 4);
        c.Text("CS ベース = FFFF0000", 240, 66, White, FontSize.Small);
        c.Text("EIP = 0000FFF0", 240, 80, White, FontSize.Small);
        if (Blink(t, 1.5)) c.Text("リセット解除!", 186, 112, Green);
        Packet(c, 196, 60, 104, 30, Loop(t, 1.6) / 1.6, Yellow, 3);
    }

    private static void W1Security(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Text("Intel (とされる)", 8, 22, Sky, FontSize.Small);
        Chain(c, [("マイクロコード", Sky), ("ACM", Sky), ("IBB を検証", Sky), ("リセットベクター", Yellow)], 8, 36, 84, 10, t, 0.4);
        c.Text("AMD (とされる)", 8, 72, Red, FontSize.Small);
        Chain(c, [("PSP (ARM) が起動", Pink), ("ファームを検証", Pink), ("DRAM 初期化", Pink), ("x86 コア起動", Yellow)], 8, 86, 84, 10, t - 1.8, 0.4);
        Tag(c, "公開資料が限られる (推定を含む)", 160, 126, false);
    }

    private static void W1ThisPc(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Window(6, 18, 180, 58, Black, Orange);
        c.Sprite("chip", 14, 26, 2);
        c.Text(Short(x.V("cpu.name"), 20), 44, 26, White, FontSize.Small);
        c.Text($"{x.V("cpu.cores")} コア / {x.V("cpu.threads")} スレッド", 44, 38, Silver, FontSize.Small);
        c.Text($"L2 {x.V("cpu.l2")}KB  L3 {x.V("cpu.l3")}KB", 44, 50, Silver, FontSize.Small);
        c.Text($"{x.V("cpu.mhz")} MHz", 44, 62, Silver, FontSize.Small);
        c.Window(194, 18, 184, 58, Black, Green);
        c.Sprite("ram", 202, 30, 2);
        var mods = x.V("mem.modules").Split(';');
        for (var i = 0; i < mods.Length && i < 3; i++) c.Text(Short(mods[i], 30), 202, 44 + i * 10, White, FontSize.Small);
        c.Text($"合計 {x.V("mem.total")} MB", 240, 30, Silver, FontSize.Small);
        // リセット終了の時点
        var fw = x.M.FirmwareTimes;
        c.Text("ファームウェアの記録 (Kernel-Boot 30)", 8, 86, Yellow, FontSize.Small);
        c.Fill(10, 104, 360, 4, Slate);
        if (fw.TryGetValue("ResetEndStart", out var re))
        {
            var px = 10 + (int)(360 * Math.Min(1, re / 1000.0) * Ease(P(t, 0.3, 1)));
            c.Fill(10, 104, px - 10, 4, Orange);
            c.Label($"リセット終了 {re} ms", Math.Min(px, 300), 112, Black, Orange);
        }
        c.Text("0", 10, 112, Silver, FontSize.Small);
        c.Text("1000 ms", 334, 112, Silver, FontSize.Small);
        Tag(c, "実測", 342, 128, true);
    }

    /*================================================================ ステージ 2 */

    private static void W2Phases(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var ph = BootFacts.UefiPhases;
        for (var i = 0; i < ph.Count; i++)
        {
            var y = 20 + i * 20;
            var lit = t > 0.2 + i * 0.5;
            Block(c, 10, y, 44, 16, ph[i].Name, lit ? Green : Slate, lit ? Black : Silver);
            if (lit) c.Text(ph[i].Role, 62, y + 3, White, FontSize.Small);
            if (i < ph.Count - 1) c.Arrow(32, y + 16, 32, y + 19, lit ? Yellow : Slate);
        }
        Pico(c, 320, 80, t);
    }

    private static void W2Car(PixelCanvas c, double t, ArtContext x)
    {
        Board(c, t);
        c.Sprite("chip", 30, 30, 4);
        c.Text("キャッシュ", 30, 80, White, FontSize.Small);
        for (var i = 0; i < 16; i++)
            c.Fill(30 + (i % 8) * 6, 92 + i / 8 * 6, 5, 5, (int)(t * 5 + i) % 3 == 0 ? Yellow : Orange);
        c.Label("PEI: キャッシュを一時メモリに", 90, 108, Black, Yellow);
        c.Sprite("ram", 200, 40, 6);
        var p = P(t, 0.8, 2.5);
        for (var i = 0; i < 24; i++)
            c.Fill(204 + (i % 12) * 7, 76 + i / 12 * 6, 5, 4, p >= 1 ? Green : ((int)(t * 12 + i * 7) % 2 == 0 ? Sky : Slate));
        c.Text(p >= 1 ? "DRAM 初期化 完了" : "DRAM を調整中…", 204, 92, p >= 1 ? Green : White, FontSize.Small);
    }

    private static void W2Smbios(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Text($"SMBIOS の構造 (この PC で {x.M.Smbios.Count} 個)", 8, 18, Yellow, FontSize.Small);
        var groups = x.M.Smbios.GroupBy(s => s.Type).OrderBy(g => g.Key).ToList();
        var max = Math.Max(1, groups.Select(g => g.Count()).DefaultIfEmpty(1).Max());
        for (var i = 0; i < groups.Count && i < 22; i++)
        {
            var col = i / 11;
            var row = i % 11;
            var g = groups[i];
            var bx = 8 + col * 188;
            var y = 32 + row * 10;
            var name = NativeProbe.SmbiosTypeName(g.Key);
            var hot = g.Key is 0 or 4 or 17 or 43;
            c.Text($"{g.Key,3}", bx, y, hot ? Yellow : Silver, FontSize.Small);
            c.Text(Short(name, 9), bx + 20, y, hot ? Yellow : White, FontSize.Small);
            c.Fill(bx + 112, y + 2, Math.Max(2, (int)(60 * g.Count() / (double)max * Ease(P(t, 0.2, 1)))), 6, hot ? Orange : Sky);
            c.Text(g.Count().ToString(), bx + 176, y, Silver, FontSize.Small);
        }
        if (groups.Count == 0) c.TextCenter("(未取得)", 192, 70, Orange);
        Tag(c, "実測", 342, 18, true);
    }

    private static void W2Acpi(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var tables = x.M.Acpi.Distinct().ToList();
        c.Text($"ACPI 表 (この PC で {x.M.Acpi.Count} 枚、同名をまとめて表示)", 8, 18, Yellow, FontSize.Small);
        for (var i = 0; i < tables.Count && i < 20; i++)
        {
            var col = i / 10;
            var row = i % 10;
            var bx = 8 + col * 188;
            var y = 32 + row * 11;
            if (t < i * 0.12) continue;
            var name = tables[i];
            var n = x.M.Acpi.Count(a => a == name);
            Block(c, bx, y, 36, 10, name, name is "APIC" or "MCFG" or "DMAR" or "TPM2" or "FACP" ? Yellow : Sky);
            c.Text(Short(BootFacts.AcpiTables.GetValueOrDefault(name, "") + (n > 1 ? $" ×{n}" : ""), 15), bx + 40, y, White, FontSize.Small);
        }
        if (tables.Count == 0) c.TextCenter("(未取得)", 192, 70, Orange);
        Tag(c, "実測", 342, 18, true);
    }

    private static void W2Bds(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Window(8, 20, 160, 70, Black, Green);
        c.Text("NVRAM の変数 (イメージ)", 14, 26, Green, FontSize.Small);
        c.Text("BootOrder = 0000,0001", 14, 40, White, FontSize.Small);
        c.Text("Boot0000 = Windows Boot Mgr", 14, 52, Yellow, FontSize.Small);
        c.Text("Boot0001 = USB", 14, 64, Silver, FontSize.Small);
        c.Sprite("disk", 200, 26, 2);
        c.Text("ESP (FAT32)", 228, 30, White, FontSize.Small);
        string[] tree = [@"\EFI\", @"  Microsoft\Boot\bootmgfw.efi", @"  Microsoft\Boot\BCD", @"  BOOT\BOOTX64.EFI (既定の入口)"];
        for (var i = 0; i < tree.Length; i++)
            c.Text(tree[i], 190, 54 + i * 12, i == 1 ? Yellow : White, FontSize.Small);
        Packet(c, 120, 58, 250, 66, Loop(t, 2) / 2, Yellow, 4);
        c.Text("見つかったら実行 → Windows Boot Manager へ", 8, 114, White, FontSize.Small);
    }

    private static void W2Time(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var fw = x.M.FirmwareTimes;
        c.Text("ファームウェアの時間 (ACPI FPDT → Kernel-Boot 30、単位ミリ秒)", 8, 18, Yellow, FontSize.Small);
        var max = Math.Max(1, fw.Values.DefaultIfEmpty(1).Max()) * 1.05;
        (string Key, string Label, int Color)[] marks =
        [
            ("ResetEndStart", "リセット終了", Orange), ("LoadOSImageStart", "OS ローダー読み込み開始", Sky),
            ("StartOSImageStart", "OS ローダー開始", Green), ("ExitBootServicesEntry", "ExitBootServices", Pink),
        ];
        c.Fill(10, 100, 364, 4, Slate);
        var grow = Ease(P(t, 0.2, 1.6));
        c.Fill(10, 100, (int)(364 * grow), 4, Green);
        for (var i = 0; i < marks.Length; i++)
        {
            if (!fw.TryGetValue(marks[i].Key, out var ms)) continue;
            var px = 10 + (int)(364 * ms / max);
            if (px > 10 + 364 * grow) continue;
            c.Fill(px, 92, 2, 16, marks[i].Color);
            c.Label($"{ms:N0} {marks[i].Label}", Math.Min(px, 250), 36 + i * 14, Black, marks[i].Color);
            c.Line(px, 46 + i * 14, px, 91, marks[i].Color);
        }
        if (fw.Count == 0) c.TextCenter("(未取得)", 192, 70, Orange);
        c.Text("0 ms", 10, 110, Silver, FontSize.Small);
        Tag(c, "実測", 342, 124, true);
    }

    /*================================================================ ステージ 3 */

    private static void W3Keys(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        (string Name, string Role, int Color)[] vaults = [("PK", "持ち主", Yellow), ("KEK", "更新の許可", Orange), ("db", "許可リスト", Green), ("dbx", "禁止リスト", Red)];
        for (var i = 0; i < vaults.Length; i++)
        {
            var bx = 14 + i * 92;
            c.Window(bx, 24, 84, 48, Black, vaults[i].Color);
            c.Sprite("key", bx + 8, 32, 2);
            c.Text(vaults[i].Name, bx + 34, 32, vaults[i].Color);
            c.Text(vaults[i].Role, bx + 8, 54, White, FontSize.Small);
        }
        // ローダーがまず dbx、次に db で調べられる
        var k = Loop(t, 4);
        var px = k < 2 ? L(10, 300, P(k, 0, 2)) : L(300, 200, P(k, 2, 1.5));
        c.Sprite("file", px, 92, 2);
        c.Text("bootmgfw.efi", px - 8, 116, White, FontSize.Small);
        if (k > 1.6 && k < 2.6) c.Label("dbx に無い", 280, 82, Black, Green);
        if (k > 3.2) { c.Label("db で署名 OK", 180, 82, Black, Green); Check(c, 166, 98); }
    }

    private static void W3Chain(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        Chain(c, [("UEFI", Green), ("bootmgfw", Sky), ("winload", Sky), ("ntoskrnl", Yellow), ("ドライバー", Orange)], 6, 50, 66, 10, t, 0.6, 20);
        for (var i = 0; i < 4; i++)
            if (t > 0.5 + i * 0.6) { Check(c, 36 + i * 76 + 38, 78); c.Text("署名", 36 + i * 76 + 22, 90, Green, FontSize.Small); }
        c.Text("前の者が、次の者の署名を確かめる", 80, 116, White, FontSize.Small);
    }

    private static void W3Certs(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var y0 = new DateOnly(2026, 1, 1);
        var y1 = new DateOnly(2027, 1, 1);
        int X(DateOnly d) => 20 + (int)(344 * (d.DayNumber - y0.DayNumber) / (double)(y1.DayNumber - y0.DayNumber));
        c.Fill(20, 100, 344, 3, Silver);
        for (var m = 1; m <= 12; m++)
        {
            var px = X(new DateOnly(2026, m, 1));
            c.Fill(px, 96, 1, 10, Slate);
            if (m % 2 == 1) c.Text($"{m}月", px - 4, 108, Silver, FontSize.Small);
        }
        var certs = BootFacts.SecureBootCerts;
        for (var i = 0; i < certs.Count; i++)
        {
            if (t < 0.3 + i * 0.5) continue;
            var px = X(certs[i].Expires);
            c.Fill(px, 30 + i * 22, 2, 70 - i * 22, Red);
            c.Label($"{certs[i].Expires:M/d} {Short(certs[i].Cert.Replace("Microsoft ", ""), 22)}", Math.Min(px - 60, 220), 22 + i * 22, White, Red);
        }
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (today >= y0 && today < y1)
        {
            var tx = X(today);
            c.Fill(tx, 92, 2, 18, Yellow);
            c.Text("今日", tx - 8, 122, Yellow, FontSize.Small);
        }
        c.Text("後継: 2023 年版の証明書 (KB5062710)", 20, 134, Silver, FontSize.Small);
    }

    private static void W3Tpm(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Window(12, 22, 120, 110, Black, Lavender);
        c.Text("TPM 2.0", 20, 28, Lavender);
        var pcrs = BootFacts.Pcrs;
        for (var i = 0; i < pcrs.Count; i++)
        {
            var y = 46 + i * 14;
            var h = (uint)((t * 7 + i * 13) * 2654435761) >> 8;
            c.Text($"PCR{pcrs[i].Pcr}", 20, y, Yellow, FontSize.Small);
            c.Text(h.ToString("x6"), 56, y, Green, FontSize.Small);
            c.Text(pcrs[i].What, 146, y, White, FontSize.Small);
        }
        var k = Loop(t, 2) / 2;
        Packet(c, 300, 20, 100, 46 + (int)(t / 2) % pcrs.Count * 14, k, Orange, 4);
        c.Text("ハッシュを積み重ねる (上書き不可)", 140, 128, Silver, FontSize.Small);
    }

    private static void W3ThisPc(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var m = x.M;
        (string Label, string Value, bool? Good)[] rows =
        [
            ("ACPI の TPM2 表", m.Acpi.Contains("TPM2") ? "あり" : "なし", m.Acpi.Contains("TPM2")),
            ("SMBIOS の TPM (Type 43)", m.Smbios.FirstOrDefault(s => s.Type == 43) is { } tp ? string.Join(" ", tp.Strings.Take(2)) : "なし", m.Smbios.Any(s => s.Type == 43)),
            ("Secure Boot (レジストリ)", x.P("secureboot"), m.SecureBootOn),
            ("VBS", x.P("vbs"), m.VbsRunning),
            ("LsaIso (資格情報の隔離)", m.BootProcesses.Any(p => p.Name == "LsaIso.exe") ? "動作中" : "なし", m.BootProcesses.Any(p => p.Name == "LsaIso.exe")),
            ("Kernel-Boot 153 (VBS)", Short(x.V("kb.153"), 28), null),
        ];
        for (var i = 0; i < rows.Length; i++)
        {
            var y = 24 + i * 18;
            if (t < i * 0.3) break;
            c.Text(rows[i].Label, 12, y, Sky, FontSize.Small);
            c.Text(rows[i].Value, 170, y, rows[i].Good switch { true => Green, false => Orange, _ => White }, FontSize.Small);
            if (rows[i].Good == true) Check(c, 360, y);
        }
        Tag(c, "実測 (管理者権限なしで読める範囲)", 12, 132, true);
    }
}

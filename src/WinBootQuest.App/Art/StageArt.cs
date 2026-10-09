using WinBootQuest.App.Engine;
using WinBootQuest.Core.Content;
using WinBootQuest.Core.Lab;
using static WinBootQuest.Core.Pixel.Palette;

namespace WinBootQuest.App.Art;

/// <summary>アニメーションが参照するもの (この PC の調査結果)。</summary>
public sealed record ArtContext(MachineFacts Facts)
{
    public MachineSnapshot M => Facts.M;
    public string P(string key) => Facts.Placeholders().TryGetValue(key, out var v) ? v : MachineFacts.Missing;
    public string V(string key) => M[key] is { Length: > 0 } v ? v : MachineFacts.Missing;
}

/// <summary>
/// ステージの各コマのアニメーション。Scene 名ごとに 1 つの描画関数を持ち、
/// t (その場面に入ってからの秒数) だけで絵が決まる。描いてよい範囲は y = Top〜Bottom。
/// 実測値が無いときは「(未取得)」を描き、例外にしない。
/// </summary>
public static partial class StageArt
{
    public const int Top = 14;
    public const int Bottom = 146;
    public const int AreaH = Bottom - Top;

    /// <summary>案内役ピコ (空色のロボット)。</summary>
    private const string PicoRemap = "6c51";

    private delegate void Painter(PixelCanvas c, double t, ArtContext x);

    private static readonly Dictionary<string, Painter> Painters = new()
    {
        ["w1_standby"] = W1Standby, ["w1_pson"] = W1PsOn, ["w1_pwrok"] = W1PwrOk, ["w1_reset"] = W1Reset, ["w1_security"] = W1Security, ["w1_thispc"] = W1ThisPc,
        ["w2_phases"] = W2Phases, ["w2_car"] = W2Car, ["w2_smbios"] = W2Smbios, ["w2_acpi"] = W2Acpi, ["w2_bds"] = W2Bds, ["w2_time"] = W2Time,
        ["w3_keys"] = W3Keys, ["w3_chain"] = W3Chain, ["w3_certs"] = W3Certs, ["w3_tpm"] = W3Tpm, ["w3_thispc"] = W3ThisPc,
        ["w4_esp"] = W4Esp, ["w4_bootmgr"] = W4Bootmgr, ["w4_winload"] = W4Winload, ["w4_options"] = W4Options, ["w4_ebs"] = W4Ebs, ["w4_fast"] = W4Fast,
        ["w5_kernel"] = W5Kernel, ["w5_pnp"] = W5Pnp, ["w5_tree"] = W5Tree, ["w5_pci"] = W5Pci, ["w5_stack"] = W5Stack, ["w5_start"] = W5Start,
        ["w6_read"] = W6Read, ["w6_filter"] = W6Filter, ["w6_disk"] = W6Disk, ["w6_irq"] = W6Irq, ["w6_dma"] = W6Dma,
        ["w7_smss"] = W7Smss, ["w7_sessions"] = W7Sessions, ["w7_orphan"] = W7Orphan, ["w7_wininit"] = W7Wininit, ["w7_logon"] = W7Logon, ["w7_timeline"] = W7Timeline,
        ["w8_scm"] = W8Scm, ["w8_deps"] = W8Deps, ["w8_svchost"] = W8Svchost, ["w8_ports"] = W8Ports, ["w8_running"] = W8Running,
        ["w9_delayed"] = W9Delayed, ["w9_process"] = W9Process, ["w9_tempdb"] = W9Tempdb, ["w9_port"] = W9Port, ["w9_conn"] = W9Conn, ["w9_tds"] = W9Tds,
        ["w10_launch"] = W10Launch, ["w10_modules"] = W10Modules, ["w10_dotnet"] = W10Dotnet, ["w10_sql"] = W10Sql, ["w10_wsl"] = W10Wsl, ["w10_end"] = W10End,
    };

    public static bool Has(string scene) => Painters.ContainsKey(scene);

    public static IEnumerable<string> SceneNames => Painters.Keys;

    public static void Draw(string scene, PixelCanvas c, double t, ArtContext x)
    {
        if (Painters.TryGetValue(scene, out var p)) p(c, t, x);
        else
        {
            Bg(c, Black);
            c.TextCenter($"(未定義の場面 {scene})", 192, 70, Red);
        }
    }

    /*================================================================ 共通の小道具 */

    private static double P(double t, double start, double dur) => Math.Clamp((t - start) / dur, 0, 1);

    private static int L(int a, int b, double p) => a + (int)Math.Round((b - a) * p);

    private static double Ease(double p) => p < 0.5 ? 2 * p * p : 1 - Math.Pow(-2 * p + 2, 2) / 2;

    private static bool Blink(double t, double hz = 2) => (int)(t * hz * 2) % 2 == 0;

    private static double Loop(double t, double period) => t % period;

    private static void Bg(PixelCanvas c, int color) => c.Fill(0, Top, PixelCanvas.W, AreaH, color);

    private static void Grid(PixelCanvas c, int bg, int line, int step = 16)
    {
        Bg(c, bg);
        for (var x = 0; x < PixelCanvas.W; x += step) c.Fill(x, Top, 1, AreaH, line);
        for (var y = Top; y < Bottom; y += step) c.Fill(0, y, PixelCanvas.W, 1, line);
    }

    /// <summary>基板の背景 (緑の基板と配線)。</summary>
    private static void Board(PixelCanvas c, double t)
    {
        Bg(c, Forest);
        c.Dither(0, Top, PixelCanvas.W, AreaH, Black, 1);
        for (var i = 0; i < 12; i++)
        {
            var y = Top + 8 + i * 11;
            c.Fill(0, y, PixelCanvas.W, 1, (i % 3 == 0) ? Green : Forest);
        }
    }

    private static int Bob(double t, double speed = 3) => (int)(Math.Sin(t * speed * Math.PI) * 1.5);

    private static void Pico(PixelCanvas c, int x, int y, double t, int scale = 2) =>
        c.Sprite("robot", x, y + Bob(t, 1.2), scale, false, PicoRemap);

    private static void Gear(PixelCanvas c, int x, int y, double t, int scale = 2, string? remap = null) =>
        c.Sprite("gear", x, y, scale, (int)(t * 6) % 2 == 1, remap);

    private static void Packet(PixelCanvas c, int x0, int y0, int x1, int y1, double p, int color, int size = 4)
    {
        var x = L(x0, x1, p);
        var y = L(y0, y1, p);
        c.Fill(x - size / 2, y - size / 2, size, size, color);
        c.Rect(x - size / 2 - 1, y - size / 2 - 1, size + 2, size + 2, Black);
    }

    private static void Check(PixelCanvas c, int x, int y, int color = Green)
    {
        c.Line(x, y + 3, x + 2, y + 5, color);
        c.Line(x + 2, y + 5, x + 7, y, color);
        c.Line(x, y + 4, x + 2, y + 6, color);
        c.Line(x + 2, y + 6, x + 7, y + 1, color);
    }

    private static void Cross(PixelCanvas c, int x, int y, int size = 7, int color = Red)
    {
        c.Line(x, y, x + size, y + size, color);
        c.Line(x + 1, y, x + size + 1, y + size, color);
        c.Line(x + size, y, x, y + size, color);
        c.Line(x + size + 1, y, x + 1, y + size, color);
    }

    private static void Block(PixelCanvas c, int x, int y, int w, int h, string text, int bg, int fg = Black, int border = Black, FontSize size = FontSize.Small)
    {
        c.Fill(x, y, w, h, bg);
        c.Rect(x, y, w, h, border);
        if (text.Length > 0)
            c.TextCenter(PixelCanvas.Ellipsis(text, w - 4, size), x + w / 2, y + (h - PixelCanvas.LineHeight(size)) / 2 + 1, fg, size);
    }

    /// <summary>「実測」「イメージ」の札。</summary>
    private static void Tag(PixelCanvas c, string text, int x, int y, bool measured) =>
        c.Label(text, x, y, Black, measured ? Green : Lavender);

    private static void Bubble(PixelCanvas c, int x, int y, string text, int tailX, int tailY, FontSize size = FontSize.Small)
    {
        var lines = text.Split('\n');
        var w = lines.Max(l => PixelCanvas.Measure(l, size)) + 8;
        var lh = PixelCanvas.LineHeight(size);
        var h = lines.Length * lh + 6;
        c.Line(tailX, tailY, x + w / 2 - 3, y + h - 1, Black);
        c.Line(tailX + 1, tailY, x + w / 2 + 3, y + h - 1, Black);
        c.Fill(x, y, w, h, White);
        c.Rect(x, y, w, h, Black);
        for (var i = 0; i < lines.Length; i++) c.Text(lines[i], x + 4, y + 3 + i * lh, Black, size);
    }

    /// <summary>左から右へ箱を並べ、矢印でつなぐ (順に光る)。</summary>
    private static void Chain(PixelCanvas c, IReadOnlyList<(string Text, int Color)> items, int x0, int y, int w, int gap, double t, double step = 0.5, int h = 18)
    {
        for (var i = 0; i < items.Count; i++)
        {
            var bx = x0 + i * (w + gap);
            var lit = t > 0.2 + i * step;
            Block(c, bx, y, w, h, items[i].Text, lit ? items[i].Color : Slate, lit ? Black : Silver);
            if (i < items.Count - 1) c.Arrow(bx + w, y + h / 2, bx + w + gap - 1, y + h / 2, lit ? Yellow : Slate);
        }
    }

    /// <summary>下から上へ (または上から下へ) 層を並べる。</summary>
    private static void Stack(PixelCanvas c, IReadOnlyList<(string Text, int Color)> layers, int x, int y0, int w, int h, int gap)
    {
        for (var i = 0; i < layers.Count; i++)
            Block(c, x, y0 + i * (h + gap), w, h, layers[i].Text, layers[i].Color);
    }

    private static string Short(string s, int max) => s.Length <= max ? s : s[..max] + "…";
}

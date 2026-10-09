using WinBootQuest.App.Engine;
using WinBootQuest.Core.Knowledge;
using WinBootQuest.Core.Lab;
using static WinBootQuest.Core.Pixel.Palette;

namespace WinBootQuest.App.Art;

/// <summary>ステージ 7〜10: セッション・サービス・SQL Server・アプリ。</summary>
public static partial class StageArt
{
    /*================================================================ ステージ 7 */

    private static ProcEntry? Proc(ArtContext x, string name, int session = -2) =>
        x.M.BootProcesses.FirstOrDefault(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase) && (session == -2 || p.Session == session));

    private static void ProcBox(PixelCanvas c, int bx, int by, string name, ProcEntry? p, int color, int w = 86)
    {
        Block(c, bx, by, w, 22, "", p is null ? Slate : color);
        c.Text(name, bx + 3, by + 2, Black, FontSize.Small);
        c.Text(p is null ? "(なし)" : $"PID {p.Pid}", bx + 3, by + 11, Navy, FontSize.Small);
    }

    private static void W7Smss(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        ProcBox(c, 140, 22, "System", Proc(x, "System"), Yellow);
        if (t > 0.6) { c.Line(183, 44, 90, 60, White); ProcBox(c, 46, 60, "Registry", Proc(x, "Registry"), Silver); }
        if (t > 1.2)
        {
            c.Line(183, 44, 240, 60, White);
            ProcBox(c, 200, 60, "smss.exe", Proc(x, "smss.exe"), Green);
            if (Proc(x, "smss.exe") is { } s) c.Label($"起動から {x.M.SecondsAfterBoot(s.Created):0.0} 秒", 200, 88, Black, Green);
        }
        c.Text("カーネル (PID 4) が最初のユーザーモードのプロセスを起こす", 8, 126, White, FontSize.Small);
        Tag(c, "実測", 342, 18, true);
    }

    private static void W7Sessions(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Window(4, 18, 186, 126, Black, Sky);
        c.Window(194, 18, 186, 126, Black, Pink);
        c.Text("セッション 0 (サービス)", 10, 22, Sky, FontSize.Small);
        c.Text("セッション 1 (画面)", 200, 22, Pink, FontSize.Small);
        c.Sprite("ghost", 80, 36, 2);
        c.Text("smss の分身 (消えた)", 50, 52, Slate, FontSize.Small);
        c.Sprite("ghost", 270, 36, 2);
        c.Text("smss の分身 (消えた)", 240, 52, Slate, FontSize.Small);
        if (t > 0.5) { ProcBox(c, 10, 66, "csrss", Proc(x, "csrss.exe", 0), Sky); ProcBox(c, 100, 66, "wininit", Proc(x, "wininit.exe", 0), Sky); }
        if (t > 1.0) { ProcBox(c, 200, 66, "csrss", Proc(x, "csrss.exe", 1), Pink); ProcBox(c, 290, 66, "winlogon", Proc(x, "winlogon.exe", 1), Pink); }
        if (t > 1.6)
        {
            ProcBox(c, 10, 100, "services", Proc(x, "services.exe"), Green, 56);
            ProcBox(c, 70, 100, "lsass", Proc(x, "lsass.exe"), Green, 56);
            ProcBox(c, 130, 100, "LsaIso", Proc(x, "LsaIso.exe"), Lavender, 56);
            ProcBox(c, 200, 100, "dwm", Proc(x, "dwm.exe"), Orange);
            ProcBox(c, 290, 100, "fontdrvhost", Proc(x, "fontdrvhost.exe", 1), Orange);
        }
    }

    private static void W7Orphan(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var cs = Proc(x, "csrss.exe", 0);
        ProcBox(c, 220, 80, "csrss.exe", cs, Sky, 100);
        c.Sprite("ghost", 80 + (int)(Math.Sin(t * 2) * 3), 40, 4);
        c.Text(cs is null ? "親 PID (未取得)" : $"親 PID {cs.ParentPid}", 60, 76, White, FontSize.Small);
        c.Text("…もう存在しない", 60, 88, Slate, FontSize.Small);
        c.Line(110, 70, 220, 90, Slate, 3, -(int)(t * 6));
        c.Text("親が先に終わっても子は動き続ける", 20, 122, White, FontSize.Small);
        Tag(c, "実測", 342, 18, true);
    }

    private static void W7Wininit(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        ProcBox(c, 150, 22, "wininit.exe", Proc(x, "wininit.exe"), Sky);
        string[] kids = ["services.exe", "lsass.exe", "LsaIso.exe"];
        for (var i = 0; i < kids.Length; i++)
        {
            if (t < 0.4 + i * 0.4) break;
            var bx = 30 + i * 120;
            c.Line(193, 44, bx + 43, 70, White);
            ProcBox(c, bx, 70, kids[i], Proc(x, kids[i]), i == 2 ? Lavender : Green);
            c.Text(BootFacts.ProcessRoles.GetValueOrDefault(kids[i], ""), bx, 96, White, FontSize.Small);
        }
        if (Proc(x, "LsaIso.exe") is not null && t > 1.6)
        {
            c.Rect(266, 64, 104, 46, Lavender);
            c.Text("VBS の安全な世界", 268, 112, Lavender, FontSize.Small);
        }
    }

    private static void W7Logon(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        Chain(c, [("winlogon", Pink), ("LogonUI", Pink), ("userinit", Orange), ("explorer", Green)], 10, 40, 82, 12, t, 0.6, 22);
        var ex = Proc(x, "explorer.exe");
        if (t > 2.2 && ex is not null)
        {
            c.Label($"explorer PID {ex.Pid}: 起動から {x.M.SecondsAfterBoot(ex.Created):0.0} 秒", 160, 76, Black, Green);
            c.Text($"(親 PID {ex.ParentPid} = 終わった userinit)", 160, 92, Silver, FontSize.Small);
        }
        c.Sprite("app", 30, 90, 3);
        c.Text("デスクトップ", 24, 128, White, FontSize.Small);
    }

    private static void W7Timeline(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var procs = x.M.BootProcesses.Where(p => p.Name is "System" or "Registry" or "smss.exe" or "wininit.exe" or "services.exe" or "lsass.exe" or "winlogon.exe" or "dwm.exe" or "explorer.exe")
            .GroupBy(p => p.Name).Select(g => g.First()).OrderBy(p => p.Created).ToList();
        c.Text("起動時刻 (LastBootUpTime) からの秒数", 8, 18, Yellow, FontSize.Small);
        c.Fill(10, 128, 364, 2, Silver);
        c.Text("0", 10, 132, Silver, FontSize.Small);
        if (procs.Count == 0 || x.M.BootTime is null) { c.TextCenter("(未取得)", 192, 70, Orange); return; }
        var max = Math.Max(1, procs.Max(p => x.M.SecondsAfterBoot(p.Created))) * 1.1;
        for (var i = 0; i < procs.Count; i++)
        {
            var s = x.M.SecondsAfterBoot(procs[i].Created);
            if (t < i * 0.25) break;
            var px = 10 + (int)(364 * s / max);
            var y = 30 + i * 11;
            c.Line(px, y + 5, px, 127, Slate);
            c.Label($"{procs[i].Name.Replace(".exe", "")} {s:0.0}秒", Math.Min(px, 300), y, Black, procs[i].Name == "explorer.exe" ? Green : Sky);
        }
        Tag(c, "実測", 342, 18, true);
    }

    /*================================================================ ステージ 8 */

    private static void W8Scm(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        Block(c, 10, 24, 120, 22, "SCM (services.exe)", Pink, Black, Black, FontSize.Normal);
        var sm = x.M.ServiceModes;
        (string Key, string Label, int Color)[] rows = [("Auto", "自動", Green), ("Manual", "手動", Sky), ("Disabled", "無効", Slate)];
        var max = Math.Max(1, sm.Values.DefaultIfEmpty(1).Max());
        for (var i = 0; i < rows.Length; i++)
        {
            var y = 60 + i * 20;
            var n = sm.GetValueOrDefault(rows[i].Key);
            c.Text(rows[i].Label, 10, y, White, FontSize.Small);
            c.Fill(50, y, (int)(250 * n / (double)max * Ease(P(t, 0.2 + i * 0.2, 0.6))), 12, rows[i].Color);
            c.Text(n.ToString(), 310, y + 1, White, FontSize.Small);
        }
        c.Text($"うち遅延開始 {x.V("svc.delayed")} 個 / 動作中 {x.V("svc.running")} 個", 150, 30, Yellow, FontSize.Small);
        Tag(c, "実測", 342, 128, true);
    }

    private static void W8Deps(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var deps = MachineSnapshot.All(x.M.Experiments.GetValueOrDefault("deps") ?? [], "dep").Select(d => d.Split('|')).Where(a => a.Length >= 4).Take(4).ToList();
        c.Text("サービス → 頼っている相手 (先に起きる)", 8, 18, Yellow, FontSize.Small);
        for (var i = 0; i < deps.Count; i++)
        {
            var y = 34 + i * 26;
            if (t < i * 0.4) break;
            Block(c, 10, y, 110, 16, deps[i][0], Pink);
            var needs = deps[i][2].Split(',', StringSplitOptions.RemoveEmptyEntries);
            for (var k = 0; k < needs.Length && k < 3; k++)
            {
                c.Arrow(k == 0 ? 120 : 140 + (k - 1) * 80 + 74, y + 8, 140 + k * 80, y + 8, Yellow);
                Block(c, 140 + k * 80, y, 74, 16, needs[k], Green);
            }
            if (needs.Length == 0) c.Text("(頼る相手なし)", 140, y + 3, Slate, FontSize.Small);
        }
        if (deps.Count == 0) c.TextCenter("(実験の結果なし)", 192, 70, Orange);
        Tag(c, "実測", 342, 128, true);
    }

    private static void W8Svchost(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var n = x.M.Int("svchost");
        var shown = Math.Min(n, (int)(t * 30));
        for (var i = 0; i < shown && i < 120; i++)
        {
            var bx = 10 + (i % 20) * 18;
            var by = 24 + (i / 20) * 16;
            c.Fill(bx, by, 14, 12, (i * 7) % 5 == 0 ? Sky : Lavender);
            c.Rect(bx, by, 14, 12, Black);
        }
        c.Text("メモリ 3.5GB 超の PC では 1 サービス 1 プロセスに分かれる", 10, 108, White, FontSize.Small);
        c.Label($"svchost.exe × {n}", 10, 124, Black, Yellow);
    }

    private static void W8Ports(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var ports = MachineSnapshot.All(x.M.Experiments.GetValueOrDefault("ports") ?? [], "port").Select(p => p.Split('|')).Where(a => a.Length >= 3).ToList();
        c.Text("待ち受けポート → プロセス (サービス)", 8, 18, Yellow, FontSize.Small);
        for (var i = 0; i < ports.Count && i < 18; i++)
        {
            var col = i / 9;
            var row = i % 9;
            var bx = 8 + col * 188;
            var y = 32 + row * 10;
            if (t < i * 0.08) break;
            var a = ports[i];
            var wsl = a[1] == "wslrelay";
            c.Text(a[0].PadLeft(5), bx, y, wsl ? Orange : Sky, FontSize.Small);
            c.Text(Short(a[1] + (a.Length > 3 && a[3].Length > 0 ? $" ({a[3]})" : ""), 26), bx + 32, y, wsl ? Orange : White, FontSize.Small);
        }
        if (ports.Count == 0) c.TextCenter("(実験の結果なし)", 192, 70, Orange);
        c.Text("橙 = wslrelay (WSL の中のサービスの窓口)", 8, 126, Orange, FontSize.Small);
    }

    private static void W8Running(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        (string Label, int N, int Color)[] items = [("プロセス", x.M.Int("os.procs"), Sky), ("サービス", x.M.Int("svc.running"), Pink), ("ドライバー", x.M.Int("drv.running"), Yellow), ("デバイス", x.M.Int("pnp.total"), Green)];
        for (var i = 0; i < items.Length; i++)
        {
            var bx = 12 + i * 92;
            var shown = (int)(items[i].N * Ease(P(t, 0.2 + i * 0.3, 1.2)));
            c.Window(bx, 40, 86, 60, Black, items[i].Color);
            c.TextCenter(items[i].Label, bx + 43, 48, items[i].Color, FontSize.Small);
            c.BigText(shown.ToString(), bx + 43 - PixelCanvas.Measure(shown.ToString()), 64, White, 2);
        }
        Pico(c, 170, 108, t, 1);
        Tag(c, "実測", 342, 124, true);
    }

    /*================================================================ ステージ 9 */

    private static void W9Delayed(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var m = x.M;
        c.Fill(10, 100, 364, 3, Silver);
        if (m.BootTime is null || m.SqlStart is null) { Grid(c, Navy, Black); c.TextCenter("SQL Server の起動時刻: (未取得)", 192, 70, Orange); return; }
        var sql = m.SecondsAfterBoot(m.SqlStart.Value);
        var ex = Proc(x, "explorer.exe") is { } e ? m.SecondsAfterBoot(e.Created) : 0;
        var max = sql * 1.15;
        int X(double s) => 10 + (int)(364 * s / max);
        c.Fill(10, 100, 364, 3, Silver);
        var grow = Ease(P(t, 0.2, 2));
        c.Fill(10, 100, (int)(364 * grow), 3, Green);
        c.Fill(X(0), 92, 2, 18, Yellow);
        c.Text("起動", X(0), 112, Yellow, FontSize.Small);
        if (ex > 0) { c.Fill(X(ex), 92, 2, 18, Sky); c.Text($"explorer {ex:0}秒", X(ex), 76, Sky, FontSize.Small); }
        if (grow >= 1)
        {
            c.Fill(X(sql), 86, 2, 24, Red);
            c.Label($"SQL Server 起動 {x.P("sql.after")}", Math.Min(X(sql) - 80, 250), 60, White, Red);
        }
        c.Text($"開始の設定: {x.P("sql.mode")}", 10, 26, White);
        Tag(c, "実測", 342, 124, true);
    }

    private static void W9Process(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        ProcBox(c, 40, 40, "services.exe", Proc(x, "services.exe"), Pink, 110);
        c.Arrow(150, 51, 220, 51, Yellow, 2, -(int)(t * 8));
        ProcBox(c, 224, 40, "sqlservr.exe", Proc(x, "sqlservr.exe"), Red, 120);
        var svc = x.M.SqlServices;
        for (var i = 0; i < svc.Count && i < 5; i++)
        {
            var y = 78 + i * 11;
            c.Text(Short(svc[i].Name, 24), 40, y, svc[i].State == "Running" ? Green : Slate, FontSize.Small);
            c.Text($"{svc[i].State} / {svc[i].StartMode}{(svc[i].Delayed ? " (遅延)" : "")}", 200, y, White, FontSize.Small);
        }
        Tag(c, "実測", 342, 18, true);
    }

    private static void W9Tempdb(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        (string Name, string Note, bool Fresh)[] dbs = [("master", "作り直さない", false), ("model", "作り直さない", false), ("msdb", "作り直さない", false), ("tempdb", x.M.TempdbCreated is { } td ? td.ToString("MM/dd HH:mm:ss") : "(未取得)", true)];
        for (var i = 0; i < dbs.Length; i++)
        {
            var bx = 20 + i * 90;
            c.Sprite("db", bx + 14, 40, 3);
            c.TextCenter(dbs[i].Name, bx + 35, 92, dbs[i].Fresh ? Yellow : White);
            c.TextCenter(dbs[i].Note, bx + 35, 108, dbs[i].Fresh ? Green : Silver, FontSize.Small);
            if (dbs[i].Fresh && Blink(t, 2)) c.Sprite("star", bx + 52, 36, 2);
        }
        c.Text($"SQL Server 起動 {(x.M.SqlStart is { } s ? s.ToString("MM/dd HH:mm:ss") : "(未取得)")}", 20, 126, White, FontSize.Small);
        Tag(c, "実測", 342, 126, true);
    }

    private static void W9Port(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Sprite("app", 20, 50, 3);
        c.Text("アプリ", 22, 88, White, FontSize.Small);
        Block(c, 170, 24, 110, 22, "SQL Browser UDP 1434", Orange);
        Block(c, 170, 90, 110, 22, $"sqlservr TCP {x.P("sql.port")}", Red, White);
        var k = Loop(t, 6);
        if (k < 2) { Packet(c, 60, 60, 170, 35, k / 2, Yellow); c.Label("SQLEXPRESS は何番?", 60, 30, Black, Yellow); }
        else if (k < 4) { Packet(c, 170, 35, 60, 60, (k - 2) / 2, Orange); c.Label($"{x.P("sql.port")} 番です", 70, 30, Black, Orange); }
        else Packet(c, 60, 66, 170, 100, (k - 4) / 2, Green);
        var udp = x.V("sql.udp");
        c.Text(udp.Contains("1434") ? $"この PC: UDP 1434 を {(udp.Contains("sqlbrowser") ? "sqlbrowser" : "?")} が待ち受け中" : "この PC の UDP 1434: (未取得)", 20, 126, White, FontSize.Small);
    }

    private static void W9Conn(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var conn = x.M.Experiments.GetValueOrDefault("sqlconn") ?? [];
        var shm = MachineSnapshot.Get(conn, "shm").Split(',');
        var tcp = MachineSnapshot.Get(conn, "tcp").Split(',');
        Lane(c, 30, "共有メモリ (同じ PC 専用)", shm, Sky, t);
        Lane(c, 80, "TCP (ネットワーク経由)", tcp, Green, t - 0.5);
        Tag(c, "実測", 342, 128, true);

        static void Lane(PixelCanvas c, int y, string title, string[] r, int color, double t)
        {
            c.Text(title, 10, y, color, FontSize.Small);
            c.Sprite("app", 14, y + 12, 2);
            c.Sprite("db", 320, y + 10, 2);
            c.Line(44, y + 24, 318, y + 24, color, 3, -(int)(t * 10));
            Packet(c, 44, y + 24, 318, y + 24, Loop(Math.Max(0, t), 1.5) / 1.5, color);
            c.Text(r.Length >= 2 ? $"{r[0]}  {r[^1]}" : "(未取得)", 60, y + 30, White, FontSize.Small);
        }
    }

    private static void W9Tds(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Sprite("app", 20, 50, 3);
        c.Sprite("db", 320, 46, 3);
        (string Name, bool ToServer)[] msgs = [("PRELOGIN", true), ("PRELOGIN 応答", false), ("LOGIN7 (認証)", true), ("LOGINACK", false), ("SQL Batch", true), ("結果の表", false)];
        var k = Loop(t, msgs.Length * 0.8 + 1);
        for (var i = 0; i < msgs.Length; i++)
        {
            var y = 24 + i * 18;
            if (k < i * 0.8) break;
            var p = P(k, i * 0.8, 0.6);
            var (a, b) = msgs[i].ToServer ? (70, 310) : (310, 70);
            c.Arrow(a, y + 12, L(a, b, p), y + 12, msgs[i].ToServer ? Yellow : Green);
            c.Text(msgs[i].Name, 140, y, White, FontSize.Small);
        }
    }

    /*================================================================ ステージ 10 */

    private static void W10Launch(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var lines = x.M.Experiments.GetValueOrDefault("child") ?? [];
        var self = MachineSnapshot.Get(lines, "self").Split(',');
        var procs = MachineSnapshot.All(lines, "proc").Select(p => p.Split(',')).Where(a => a.Length >= 3).ToList();
        Block(c, 140, 22, 110, 18, self.Length >= 1 ? $"PowerShell {self[0]}" : "PowerShell", Sky);
        var cmd = procs.FirstOrDefault(a => a[2].Equals("cmd.exe", StringComparison.OrdinalIgnoreCase));
        if (t > 0.5 && cmd is not null) { c.Line(195, 40, 195, 54, White); Block(c, 140, 54, 110, 18, $"cmd.exe {cmd[0]}", Green); }
        var kids = procs.Where(a => cmd is not null && a[1] == cmd[0]).ToList();
        for (var i = 0; i < kids.Count && i < 3; i++)
        {
            if (t < 1 + i * 0.4) break;
            var bx = 60 + i * 120;
            c.Line(195, 72, bx + 55, 90, White);
            Block(c, bx, 90, 110, 18, $"{kids[i][2]} {kids[i][0]}", Orange);
        }
        if (procs.Count == 0) c.TextCenter("(実験の結果なし)", 192, 70, Orange);
        c.Text("CreateProcess → 親子関係ができる", 20, 126, White, FontSize.Small);
        Tag(c, "実測", 342, 126, true);
    }

    private static void W10Modules(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var mods = x.M.Modules;
        c.Text($"このゲームのプロセスに読み込まれた順 ({mods.Count} 個)", 8, 18, Yellow, FontSize.Small);
        var shown = Math.Min(mods.Count, (int)(t / 0.1) + 1);
        for (var i = 0; i < shown && i < 33; i++)
        {
            var col = i / 11;
            var row = i % 11;
            var name = mods[i];
            var hot = name is "ntdll.dll" or "KERNEL32.DLL" or "KERNELBASE.dll" or "hostfxr.dll" or "hostpolicy.dll" or "coreclr.dll" or "System.Private.CoreLib.dll";
            c.Text($"{i + 1,2} {Short(name, 18)}", 8 + col * 126, 32 + row * 10, hot ? Yellow : White, FontSize.Small);
        }
        if (mods.Count == 0) c.TextCenter("(未取得)", 192, 70, Orange);
        Tag(c, "実測", 342, 18, true);
    }

    private static void W10Dotnet(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        Chain(c, [("apphost (.exe)", Sky), ("hostfxr", Green), ("hostpolicy", Green), ("coreclr", Yellow), ("CoreLib", Orange)], 6, 40, 66, 10, t, 0.5);
        var mods = x.M.Modules.ToList();
        string[] names = ["hostfxr.dll", "hostpolicy.dll", "coreclr.dll", "System.Private.CoreLib.dll"];
        for (var i = 0; i < names.Length; i++)
        {
            var pos = mods.FindIndex(m => m.Equals(names[i], StringComparison.OrdinalIgnoreCase)) + 1;
            c.Text(pos > 0 ? $"{pos} 番目" : "-", 82 + i * 76, 64, Silver, FontSize.Small);
        }
        c.Text("runtimeconfig.json → 使う .NET を決め、deps.json → 読む DLL を決める", 6, 94, White, FontSize.Small);
        c.Text($"この PC の .NET: {Short(x.V("dotnet").Replace(";", " / "), 60)}", 6, 112, Silver, FontSize.Small);
        Tag(c, "読み込み順は実測", 270, 128, true);
    }

    private static void W10Sql(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        Path6(c, t, [("アプリ (ADO.NET)", Green), ("TDS (共有メモリ / TCP)", Sky), ("sqlservr.exe", Red), ("ReadFile → ntdll → syscall", Sky), ("NTFS → disk", Yellow), ($"{x.P("disk.driver")} → SSD", Orange)], 60, 20, 220, 16);
        c.Text("全部の層を通る", 290, 70, White, FontSize.Small);
    }

    private static void W10Wsl(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Window(6, 20, 200, 120, Black, Sky);
        c.Text("Windows", 12, 26, Sky, FontSize.Small);
        c.Sprite("app", 20, 44, 2);
        c.Text("localhost:5432", 50, 50, White, FontSize.Small);
        Block(c, 20, 90, 120, 18, "wslrelay.exe", Orange);
        c.Window(214, 20, 164, 120, Black, Lavender);
        c.Text("WSL2 (Hyper-V の軽量 VM)", 220, 26, Lavender, FontSize.Small);
        c.Sprite("penguin", 260, 50, 3);
        Block(c, 240, 100, 110, 18, "PostgreSQL :5432", Green);
        var k = Loop(t, 3) / 3;
        if (k < 0.5) Packet(c, 60, 62, 80, 98, k * 2, Yellow);
        else Packet(c, 140, 99, 240, 109, (k - 0.5) * 2, Yellow);
        c.Text($"wslrelay: {Short(x.P("wsl.ports"), 20)}", 12, 122, White, FontSize.Small);
    }

    private static void W10End(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        for (var i = 0; i < 40; i++) c.Pixel((i * 97) % 384, Top + (i * 53) % 60, (i + (int)(t * 4)) % 5 == 0 ? Yellow : Silver);
        (string Icon, string Label)[] steps = [("bolt", "電源"), ("rom", "UEFI"), ("key", "信頼"), ("file", "ローダー"), ("chip", "カーネル"), ("gear", "デバイス"), ("app", "セッション"), ("db", "SQL"), ("star", "アプリ")];
        var y = 92;
        c.Fill(10, y + 20, 364, 3, Peach);
        for (var i = 0; i < steps.Length; i++)
        {
            var sx = 14 + i * 41;
            var (w, h) = PixelCanvas.SpriteSize(steps[i].Icon);
            var lit = t > i * 0.35;
            c.Sprite(steps[i].Icon, sx + (14 - w) / 2, y + 18 - h, 1, false, lit ? null : "05152535455565768595a5b5c5d5e5f5");
            c.TextCenter(steps[i].Label, sx + 7, y + 26 + i % 2 * 12, lit ? White : Slate, FontSize.Small);
        }
        Pico(c, L(4, 340, Ease(P(t, 0, 3.4))), 58, t, 2);
        if (t > 3.5) c.LabelCenter("全行程クリア!", 192, 24, Black, Yellow, FontSize.Normal);
    }
}

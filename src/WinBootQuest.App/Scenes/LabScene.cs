using System.Collections.Concurrent;
using WinBootQuest.App.Engine;
using WinBootQuest.Core.Knowledge;
using WinBootQuest.Core.Lab;
using static WinBootQuest.Core.Pixel.Palette;

namespace WinBootQuest.App.Scenes;

/// <summary>
/// 実機ラボ。この PC を本当に調べて (PowerShell の読み取り専用スクリプトと Windows API)、結果をタブで見せる。
/// 管理者権限は要らない。取れない項目 (Secure Boot の正式な状態など) は控えめに表示する。
/// </summary>
public sealed class LabScene : Scene
{
    public static readonly string[] Tabs = ["概要", "ファーム", "起動", "デバイスの木", "ドライバー", "サービス", "SQL", "アプリ", "実験"];

    private readonly Func<Scene> _back;
    private int _scroll;
    private string _status;
    private Task? _job;
    private readonly ConcurrentQueue<Action> _done = new();
    private readonly ConcurrentQueue<string> _progress = new();

    public int Tab { get; set; }
    public bool Offline { get; init; }
    public bool Busy => _job is { IsCompleted: false };

    public LabScene(Game game, Func<Scene> back, bool offline = false) : base(game)
    {
        _back = back;
        Offline = offline || game.Headless || !PowerShellRunner.IsAvailable();
        _status = game.Machine.IsBundled
            ? "いまは作者の PC の控えを表示中。Enter でこの PC を調べます (読むだけ・管理者権限は不要)。"
            : $"この PC を {game.Machine.CapturedAt:MM/dd HH:mm} に調べた結果を表示中。Enter で調べ直します。";
    }

    public override void Update(double dt)
    {
        base.Update(dt);
        while (_done.TryDequeue(out var a)) a();
        while (_progress.TryDequeue(out var p)) _status = p;
    }

    private void Capture()
    {
        if (Busy || Offline) return;
        Game.Sfx.Play(Sound.Confirm);
        _job = Task.Run(() =>
        {
            var m = MachineSnapshot.Capture(s => _progress.Enqueue(s));
            _done.Enqueue(() =>
            {
                if (m.IsComplete)
                {
                    Game.UpdateMachine(m);
                    _status = $"この PC を調べました ({DateTime.Now:HH:mm:ss})。台詞と絵もこの PC の値に変わります。";
                    Game.Sfx.Play(Sound.Correct);
                }
                else
                {
                    _status = "調べきれませんでした (PowerShell が途中で止まった可能性)。";
                    Game.Sfx.Play(Sound.Wrong);
                }
            });
        });
    }

    private void RunExperiment(int index)
    {
        if (Busy || Offline || index >= ProbeScript.Experiments.Count) return;
        var e = ProbeScript.Experiments[index];
        Game.Sfx.Play(Sound.Confirm);
        _status = $"{e.Title} を実行中…";
        _job = Task.Run(() =>
        {
            var lines = MachineSnapshot.RunExperiment(e);
            _done.Enqueue(() =>
            {
                Game.RecordExperiment(e.Id, lines);
                _status = $"{e.Title} が終わりました。";
                Game.Sfx.Play(Sound.Correct);
            });
        });
    }

    /*================================================================ 描画 */

    public override void Draw(PixelCanvas c)
    {
        c.Clear(Navy);
        var m = Game.Machine;
        Ui.Hud(c, "実機ラボ (この PC)", m.IsBundled ? "控えを表示中" : $"調査 {m.CapturedAt:MM/dd HH:mm}", Green);

        var tx = 4;
        var ty = 16;
        for (var i = 0; i < Tabs.Length; i++)
        {
            var w = PixelCanvas.Measure(Tabs[i], FontSize.Small) + 8;
            if (tx + w > 380) { tx = 4; ty += 13; }
            c.Fill(tx, ty, w, 12, i == Tab ? Yellow : Slate);
            c.Text(Tabs[i], tx + 4, ty + 1, Black, FontSize.Small);
            tx += w + 2;
        }
        var top = ty + 14;
        c.Window(2, top, 380, 148 - top, Black, Yellow);
        var lines = Body();
        var max = (148 - top - 8) / 10;
        _scroll = Math.Clamp(_scroll, 0, Math.Max(0, lines.Count - max));
        for (var i = 0; i < max && _scroll + i < lines.Count; i++)
        {
            var (text, col) = lines[_scroll + i];
            var y = top + 5 + i * 10;
            var tab = text.IndexOf('\t');
            if (tab >= 0)
            {
                c.Text(PixelCanvas.Ellipsis(text[..tab], 92, FontSize.Small), 8, y, Sky, FontSize.Small);
                c.Text(PixelCanvas.Ellipsis(text[(tab + 1)..], 270, FontSize.Small), 104, y, col, FontSize.Small);
            }
            else c.Text(PixelCanvas.Ellipsis(text, 366, FontSize.Small), 8, y, col, FontSize.Small);
        }
        if (lines.Count > max)
        {
            c.Fill(377, top + 4, 2, 148 - top - 10, Slate);
            c.Fill(376, top + 4 + (int)((148 - top - 22) * _scroll / (double)Math.Max(1, lines.Count - max)), 4, 10, Silver);
        }

        c.Window(2, 150, 380, 64, Navy, Green);
        var st = PixelCanvas.Wrap(_status, 340, FontSize.Small);
        for (var i = 0; i < st.Count && i < 2; i++) c.Text(st[i], 10, 156 + i * 11, Busy ? Yellow : White, FontSize.Small);
        c.Text("←→ タブ  ↑↓/PgUp/PgDn スクロール  Enter この PC を調べる", 10, 182, Silver, FontSize.Small);
        c.Text(Tab == 8 ? "1〜5 で実験を実行   Esc もどる" : "PowerShell の読み取り専用スクリプト + Windows API   Esc もどる", 10, 196, Silver, FontSize.Small);
        if (Busy) c.Sprite("robot", 350, 176, 1, false, "6c51");
    }

    /// <summary>今のタブの本文 (行と色)。"見出し\t値" の行は 2 列で描く。</summary>
    public List<(string Text, int Color)> Body()
    {
        var m = Game.Machine;
        var list = new List<(string, int)>();
        void Kv(string k, string v, int col = White) => list.Add(($"{k}\t{(v.Length == 0 ? "-" : v)}", col));
        void Line(string s, int col = White) => list.Add((s, col));

        if (!m.IsComplete && Tab != 8)
        {
            Line("まだ調べていません。Enter で調べます。", Orange);
            return list;
        }

        switch (Tab)
        {
            case 0:
                Kv("OS", $"{m["os.caption"]} {m["os.display"]} (ビルド {m["os.build"]})");
                Kv("起動時刻", m["os.boot"]);
                Kv("CPU", $"{m["cpu.name"]} {m["cpu.cores"]} コア / {m["cpu.threads"]} スレッド");
                Kv("メモリ", m["mem.modules"]);
                Kv("ディスク", m["disks"]);
                Kv("ボリューム", m["volumes"]);
                Kv("ネットワーク", m["net"]);
                Kv("ファーム", $"{m["fw.type"]} / {m["bios.vendor"]} {m["bios.version"]} ({m["bios.date"]})");
                Kv("プロセス", $"{m["os.procs"]} 個 / サービス動作中 {m["svc.running"]} / ドライバー動作中 {m["drv.running"]}");
                Kv("デバイス", $"{m.Tree.Count} 個 (問題あり {m["pnp.problem"]})");
                break;
            case 1:
                Kv("種類", $"{m["fw.type"]} (GetFirmwareType: {m["native.fw"]})");
                Kv("SMBIOS", $"{m["smbios"]} 版 / 構造 {m.Smbios.Count} 個");
                foreach (var g in m.Smbios.GroupBy(s => s.Type).OrderBy(g => g.Key))
                    Kv($"  Type {g.Key}", $"{NativeProbe.SmbiosTypeName(g.Key)} ×{g.Count()}  {string.Join(" / ", g.First().Strings.Take(3))}", Silver);
                Kv("ACPI", $"{m.Acpi.Count} 枚");
                foreach (var a in m.Acpi.Distinct()) Kv($"  {a}", $"{BootFacts.AcpiTables.GetValueOrDefault(a, "")} ×{m.Acpi.Count(x => x == a)}", Silver);
                break;
            case 2:
                foreach (var (k, v) in m.FirmwareTimes) Kv(k switch { "ResetEndStart" => "リセット終了", "LoadOSImageStart" => "ローダー読込開始", "StartOSImageStart" => "ローダー開始", "ExitBootServicesEntry" => "EBS 入口", "ExitBootServicesExit" => "EBS 出口", _ => k }, $"{v:N0} ms (ファームウェアの記録 / ACPI FPDT)");
                Kv("起動オプション", m.LoadOptions);
                Kv("BootType", m.BootType?.ToString() ?? "-");
                Kv("高速スタート", m["hiberboot"] == "1" ? "有効" : m["hiberboot"] == "0" ? "無効" : "-");
                Kv("Secure Boot", m.SecureBootOn switch { true => "オン", false => "オフ", _ => "不明" } + " (レジストリ。正式な確認は管理者権限が必要)");
                Kv("VBS", $"状態 {m["vbs.status"]} / 動作中のサービス {m["vbs.running"]}");
                Kv("パーティション", m["partitions"]);
                Line("起動のころのプロセス (起動からの秒数):", Yellow);
                foreach (var p in m.BootProcesses)
                    Kv($"  {p.Name}", $"PID {p.Pid} 親 {p.ParentPid} セッション {p.Session}  +{m.SecondsAfterBoot(p.Created):0.0} 秒  {BootFacts.ProcessRoles.GetValueOrDefault(p.Name, "")}", Silver);
                break;
            case 3:
                foreach (var n in m.Tree)
                {
                    var col = n.Enumerator switch { "PCI" => Yellow, "ACPI" or "ACPI_HAL" => Green, "USB" => Orange, "SWD" => Lavender, _ => White };
                    Line($"{new string(' ', n.Depth * 2)}{(n.Name.Length > 0 ? n.Name : n.Id)}  [{n.Enumerator}{(n.Service.Length > 0 ? " / " + n.Service : "")}]", n.Problem != 0 ? Red : col);
                }
                break;
            case 4:
                Kv("開始の種類", m["drv.modes"]);
                Kv("動作中", m["drv.running"]);
                Line("BOOT_START で動作中のドライバー:", Yellow);
                foreach (var chunk in m.BootDrivers.Chunk(6)) Line("  " + string.Join("  ", chunk), Silver);
                Line("PCI デバイス:", Yellow);
                foreach (var p in m.Pci) Kv($"  {p.Vendor}:{p.Device}", $"{BootFacts.VendorOf(p.Vendor)} {p.Name} [{p.Service}]", Silver);
                break;
            case 5:
                Kv("開始の種類", m["svc.modes"]);
                Kv("遅延開始", m["svc.delayed"]);
                Kv("svchost", m["svchost"]);
                Line("待ち受けポート:", Yellow);
                foreach (var (proc, ports) in m.Listeners) Kv($"  {proc}", ports, proc == "wslrelay" ? Orange : Silver);
                break;
            case 6:
                foreach (var s in m.SqlServices) Kv(s.Name, $"{s.State} / {s.StartMode}{(s.Delayed ? " (遅延)" : "")} / PID {s.Pid}");
                Kv("TCP", m["sql.listen"]);
                Kv("UDP 1434", m["sql.udp"]);
                var q = m.SqlQuery;
                string[] labels = ["起動時刻", "版", "エディション", "tempdb 作成", "この接続", "DB の数"];
                for (var i = 0; i < q.Count && i < labels.Length; i++) Kv(labels[i], q[i], i == 3 ? Yellow : White);
                if (q.Count == 0) Line("sqlcmd で問い合わせできませんでした (SQL Server が無い・止まっている など)", Orange);
                break;
            case 7:
                Kv(".NET", m["dotnet"].Replace(";", " / "));
                Line($"このゲームのプロセスの DLL ({m.Modules.Count} 個、読み込まれた順):", Yellow);
                foreach (var chunk in m.Modules.Select((n, i) => $"{i + 1}.{n}").Chunk(3)) Line("  " + string.Join("  ", chunk), Silver);
                break;
            case 8:
                for (var i = 0; i < ProbeScript.Experiments.Count; i++)
                {
                    var e = ProbeScript.Experiments[i];
                    var has = m.Experiments.TryGetValue(e.Id, out var res);
                    Line($"{i + 1}. {e.Title} — {e.Purpose}", has ? Green : White);
                    foreach (var l in (res ?? []).Take(8)) Line("     " + l, Silver);
                    if (!has) Line("     まだ実行していません", Slate);
                }
                break;
        }
        return list;
    }

    /*================================================================ 操作 */

    public override void Key(Keys key)
    {
        switch (key)
        {
            case Keys.Left:
                Tab = (Tab + Tabs.Length - 1) % Tabs.Length;
                _scroll = 0;
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Right:
            case Keys.Tab:
                Tab = (Tab + 1) % Tabs.Length;
                _scroll = 0;
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Down:
                _scroll++;
                break;
            case Keys.Up:
                _scroll = Math.Max(0, _scroll - 1);
                break;
            case Keys.PageDown:
                _scroll += 9;
                break;
            case Keys.PageUp:
                _scroll = Math.Max(0, _scroll - 9);
                break;
            case Keys.Enter:
            case Keys.Space:
                Capture();
                break;
            case >= Keys.D1 and <= Keys.D5:
                if (Tab == 8) RunExperiment(key - Keys.D1);
                break;
            case >= Keys.NumPad1 and <= Keys.NumPad5:
                if (Tab == 8) RunExperiment(key - Keys.NumPad1);
                break;
            case Keys.Escape:
                Game.Go(_back());
                break;
        }
    }

    public override void Click(int x, int y, MouseButtons button)
    {
        if (button == MouseButtons.Right) { Game.Go(_back()); return; }
        var tx = 4;
        var ty = 16;
        for (var i = 0; i < Tabs.Length; i++)
        {
            var w = PixelCanvas.Measure(Tabs[i], FontSize.Small) + 8;
            if (tx + w > 380) { tx = 4; ty += 13; }
            if (x >= tx && x < tx + w && y >= ty && y < ty + 12)
            {
                Tab = i;
                _scroll = 0;
                return;
            }
            tx += w + 2;
        }
    }
}

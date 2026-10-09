using WinBootQuest.App;
using WinBootQuest.App.Art;
using WinBootQuest.App.Engine;
using WinBootQuest.App.Scenes;
using WinBootQuest.Core.Content;
using WinBootQuest.Core.Game;
using WinBootQuest.Core.Lab;

namespace WinBootQuest.Tests;

internal static class TestGame
{
    public static Game Create(GameProgress? progress = null, MachineSnapshot? machine = null) =>
        new(progress ?? new GameProgress(), Path.Combine(Path.GetTempPath(), "wbq_never.json"),
            machine ?? MachineSnapshot.Bundled(), Path.Combine(Path.GetTempPath(), "wbq_machine_never.json"), headless: true);
}

public static class TextFitTests
{
    [Test]
    public static void すべての台詞が会話窓3行に収まる_控え()
    {
        using var game = TestGame.Create();
        foreach (var s in StageCatalog.All)
            foreach (var b in s.Beats)
            {
                var text = game.Facts.Fill(b.Text);
                var n = PixelCanvas.Wrap(text, Ui.DialogTextWidth).Count;
                Assert.True(n <= Ui.DialogMaxLines, $"STAGE {s.No} {b.Scene}: {n} 行「{text}」");
            }
    }

    [Test]
    public static void すべての台詞が会話窓3行に収まる_空の控え()
    {
        using var game = TestGame.Create(machine: new MachineSnapshot());
        foreach (var b in StageCatalog.All.SelectMany(s => s.Beats))
        {
            var text = game.Facts.Fill(b.Text);
            Assert.True(PixelCanvas.Wrap(text, Ui.DialogTextWidth).Count <= Ui.DialogMaxLines, text);
        }
    }

    [Test]
    public static void クイズと用語が枠に収まる()
    {
        foreach (var q in StageCatalog.All.SelectMany(s => s.Quiz))
        {
            Assert.True(PixelCanvas.Wrap(q.Question, 320).Count <= 2, q.Question);
            Assert.True(q.Choices.All(c => PixelCanvas.Measure(c) <= 300), q.Question);
            Assert.True(PixelCanvas.Wrap("せいかい!  " + q.Explanation, Ui.DialogTextWidth).Count <= Ui.DialogMaxLines, q.Explanation);
        }
        foreach (var t in StageCatalog.All.SelectMany(s => s.Terms))
        {
            var wl = PixelCanvas.Wrap(t.Word, 184).Count;
            Assert.True(wl <= 2, t.Word);
            Assert.True(PixelCanvas.Wrap(t.Description, 184).Count <= 9 - wl, t.Word);
        }
        foreach (var s in StageCatalog.All)
        {
            Assert.True(PixelCanvas.Measure(s.Goal) <= 350, s.Goal);
            Assert.True(PixelCanvas.Measure($"STAGE {s.No}  {s.Title}") <= 290, s.Title);
        }
    }
}

public static class ArtTests
{
    [Test]
    public static void 台本の場面と描画関数が一対一()
    {
        var used = StageCatalog.All.SelectMany(s => s.Beats).Select(b => b.Scene).ToHashSet();
        foreach (var u in used) Assert.True(StageArt.Has(u), $"描画関数がない: {u}");
        foreach (var n in StageArt.SceneNames) Assert.True(used.Contains(n), $"使われていない: {n}");
    }

    private static void DrawAll(MachineSnapshot m)
    {
        using var c = new PixelCanvas();
        var ctx = new ArtContext(new MachineFacts(m));
        var plain = new List<string>();
        foreach (var name in StageArt.SceneNames)
            foreach (var t in new[] { 0.0, 0.4, 1.9, 3.3, 5.2, 13.7 })
            {
                c.Clear(0);
                StageArt.Draw(name, c, t, ctx);
                var colors = new HashSet<int>();
                for (var y = StageArt.Top; y < StageArt.Bottom; y += 7)
                    for (var x = 0; x < PixelCanvas.W; x += 7)
                        colors.Add(c.Buffer.GetPixel(x, y).ToArgb());
                if (colors.Count < 3) plain.Add($"{name} t={t}");
                for (var y = StageArt.Bottom + 4; y < PixelCanvas.H; y += 3)
                    for (var x = 0; x < PixelCanvas.W; x += 3)
                        Assert.Equal(System.Drawing.Color.Black.ToArgb(), c.Buffer.GetPixel(x, y).ToArgb(), $"{name} t={t} が会話窓 ({x},{y}) に描いた");
            }
        Assert.True(plain.Count == 0, "ほぼ無地: " + string.Join(", ", plain));
    }

    [Test]
    public static void 控えのデータで全場面を描ける() => DrawAll(MachineSnapshot.Bundled());

    [Test]
    public static void データが空でも全場面を描ける() => DrawAll(new MachineSnapshot());
}

public static class SceneTests
{
    [Test]
    public static void 台詞は1回目で全文2回目で次へ()
    {
        using var game = TestGame.Create();
        var s = new StageScene(game, StageCatalog.Get(1));
        game.Go(s, fade: false);
        s.Update(0.05);
        Assert.False(s.TextDone);
        s.Next();
        Assert.True(s.TextDone);
        s.Next();
        Assert.Equal(1, s.BeatIndex);
        s.Prev();
        Assert.Equal(0, s.BeatIndex);
    }

    [Test]
    public static void 最後のコマの次はクイズ_クイズの後は結果()
    {
        using var game = TestGame.Create();
        var st = StageCatalog.Get(10);
        var s = new StageScene(game, st, st.Beats.Count - 1);
        game.Go(s, fade: false);
        s.CompleteText();
        s.Next();
        var q = (QuizScene)game.Current;
        for (var i = 0; i < st.Quiz.Count; i++)
        {
            q.Choose(q.CorrectShownIndex);
            q.NextQuestion();
        }
        Assert.True(game.Current is ResultScene);
        Assert.True(game.Progress.Of(10).Cleared);
    }

    [Test]
    public static void マップは10ステージで鍵のかかった所には入れない()
    {
        using var game = TestGame.Create();
        Assert.Equal(10, MapScene.Nodes.Length);
        var m = new MapScene(game, 5);
        game.Go(m, fade: false);
        m.Key(Keys.Enter);
        Assert.True(game.Current is MapScene);
        game.Go(new MapScene(game, 1), fade: false);
        game.Current.Key(Keys.Enter);
        Assert.True(game.Current is StageScene);
    }

    [Test]
    public static void タイトルから各画面へ()
    {
        using var game = TestGame.Create();
        void Pick(int index, Type expected)
        {
            var t = new TitleScene(game);
            game.Go(t, fade: false);
            for (var i = 0; i < index; i++) t.Key(Keys.Down);
            t.Key(Keys.Enter);
            Assert.Equal(expected, game.Current.GetType());
        }
        Pick(0, typeof(MapScene));
        Pick(1, typeof(LabScene));
        Pick(2, typeof(GlossaryScene));
    }

    [Test]
    public static void 図鑑の全項目を描ける()
    {
        using var game = TestGame.Create();
        var g = new GlossaryScene(game, () => new TitleScene(game));
        game.Go(g, fade: false);
        using var c = new PixelCanvas();
        var n = StageCatalog.All.Sum(s => s.Terms.Count);
        for (var i = 0; i < n; i++)
        {
            g.Select(i);
            g.Draw(c);
        }
        g.Key(Keys.Escape);
        Assert.True(game.Current is TitleScene);
    }

    [Test]
    public static void ラボの全タブを描ける_控えでも空でも()
    {
        foreach (var m in new[] { MachineSnapshot.Bundled(), new MachineSnapshot() })
        {
            using var game = TestGame.Create(machine: m);
            var l = new LabScene(game, () => new TitleScene(game), offline: true);
            using var c = new PixelCanvas();
            for (var i = 0; i < LabScene.Tabs.Length; i++)
            {
                l.Tab = i;
                l.Draw(c);
                if (m.IsComplete) Assert.True(l.Body().Count > 3, $"タブ {LabScene.Tabs[i]} が空");
            }
            l.Key(Keys.Right);
            l.Key(Keys.Down);
            l.Key(Keys.PageDown);
            l.Key(Keys.D1);
            Assert.False(l.Busy, "オフラインでは実験を走らせない");
        }
    }

    [Test]
    public static void デバイスの木のタブは全ノードを並べる()
    {
        using var game = TestGame.Create();
        var l = new LabScene(game, () => new TitleScene(game), offline: true) { Tab = Array.IndexOf(LabScene.Tabs, "デバイスの木") };
        Assert.True(l.Body().Count >= game.Machine.Tree.Count);
    }

    [Test]
    public static void 調べ直すと控えから切り替わり実験は残る()
    {
        using var game = TestGame.Create();
        Assert.True(game.Machine.IsBundled);
        // 作者の PC の実験結果は、この PC の結果に混ぜない
        game.UpdateMachine(new MachineSnapshot { CapturedAt = DateTime.Now });
        Assert.Equal(0, game.Machine.Experiments.Count);
        game.RecordExperiment("deps", ["dep=a|Running|b|"]);
        var exps = game.Machine.Experiments.Count;
        var m = new MachineSnapshot { CapturedAt = DateTime.Now };
        m.Values["cpu.name"] = "Test CPU";
        m.Values["end"] = "ok";
        game.UpdateMachine(m);
        Assert.False(game.Machine.IsBundled);
        Assert.Equal("Test CPU", game.Facts.Placeholders()["cpu"]);
        Assert.Equal(exps, game.Machine.Experiments.Count);
        game.RecordExperiment("child", ["self=1,2,powershell"]);
        Assert.Equal("self=1,2,powershell", game.Machine.Experiments["child"].Single());
        File.Delete(game.MachinePath);
    }
}

/// <summary>この PC を本当に調べる結合テスト (読むだけ)。</summary>
public static class MachineIntegrationTests
{
    [Test]
    public static void 実機でWindowsのAPIから読める()
    {
        Assert.True(NativeProbe.FirmwareType() is "UEFI" or "BIOS", NativeProbe.FirmwareType());
        var tree = NativeProbe.DeviceTree();
        Assert.True(tree.Count > 20, $"デバイス {tree.Count}");
        Assert.Equal(-1, tree[0].Parent);
        Assert.True(tree.Skip(1).All(n => n.Parent >= 0 && n.Parent < tree.Count && tree[n.Parent].Depth == n.Depth - 1));
        Assert.True(NativeProbe.PathToRoot(tree, tree.Count - 1)[^1] == tree[0]);
        var mods = NativeProbe.OwnModules();
        Assert.True(mods.Take(3).Any(m => m.Equals("ntdll.dll", StringComparison.OrdinalIgnoreCase)), string.Join(",", mods.Take(3)));
        Assert.True(mods.Any(m => m.Equals("coreclr.dll", StringComparison.OrdinalIgnoreCase)));
        var smbios = NativeProbe.ParseSmbios(NativeProbe.RawSmbios());
        Assert.True(smbios.Any(s => s.Type == 0), "BIOS 情報がない");
        Assert.True(NativeProbe.AcpiTables().Count > 3);
    }

    [Test]
    public static void 実機で診断スクリプトが最後まで流れる()
    {
        if (!PowerShellRunner.IsAvailable())
        {
            Console.WriteLine("       (PowerShell なし: 省略)");
            return;
        }
        var m = MachineSnapshot.Capture();
        Assert.True(m.IsComplete, "end=ok まで届かなかった");
        Assert.True(m["os.caption"].Contains("Windows"), m["os.caption"]);
        Assert.True(m.BootTime is not null, "起動時刻");
        Assert.True(m.BootProcesses.Any(p => p.Name.Equals("smss.exe", StringComparison.OrdinalIgnoreCase)), "smss.exe がない");
        Assert.True(m.ServiceModes.Count > 0);
        Assert.True(m.Tree.Count > 20);
    }

    [Test]
    public static void 実機で子プロセスの親子関係()
    {
        if (!PowerShellRunner.IsAvailable()) return;
        var lines = MachineSnapshot.RunExperiment(ProbeScript.Experiments.Single(e => e.Id == "child"));
        var self = MachineSnapshot.Get(lines, "self").Split(',');
        var procs = MachineSnapshot.All(lines, "proc").Select(p => p.Split(',')).ToList();
        var cmd = procs.SingleOrDefault(a => a[2].Equals("cmd.exe", StringComparison.OrdinalIgnoreCase));
        Assert.NotNull(cmd, string.Join(" | ", lines));
        Assert.Equal(self[0], cmd![1]);
        Assert.True(procs.Any(a => a[1] == cmd[0]), "cmd の子がいない");
    }
}

public static class ShotTests
{
    [Test]
    public static void 自動撮影で全画面を保存する()
    {
        var dir = Path.Combine(Path.GetTempPath(), "wbq_shots_" + Guid.NewGuid().ToString("N")[..8]);
        var n = Shots.Run(dir, MachineSnapshot.Bundled(), 1);
        var beats = StageCatalog.All.Sum(s => s.Beats.Count);
        Assert.Equal(2 + beats + 4 + LabScene.Tabs.Length, n);
        Assert.Equal(72, n);
        Assert.Equal(n, Directory.GetFiles(dir, "*.png").Length);
        Assert.False(File.Exists(Path.Combine(dir, "machine.json")), "撮影中に保存してはいけない");
        Directory.Delete(dir, true);
    }
}

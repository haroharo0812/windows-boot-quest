using WinBootQuest.Core.Content;
using WinBootQuest.Core.Game;
using WinBootQuest.Core.Lab;

namespace WinBootQuest.App.Engine;

/// <summary>画面 1 枚分 (タイトル・マップ・ステージ・クイズ・ラボ…)。</summary>
public abstract class Scene
{
    protected Scene(Game game) => Game = game;

    protected Game Game { get; }

    /// <summary>この画面に来てからの経過秒。</summary>
    public double Time { get; set; }

    public virtual void Update(double dt) => Time += dt;

    public abstract void Draw(PixelCanvas c);

    public virtual void Key(Keys key)
    {
    }

    /// <summary>クリック位置はキャンバス座標 (384×216)。</summary>
    public virtual void Click(int x, int y, MouseButtons button)
    {
    }

    public virtual void Leave()
    {
    }
}

/// <summary>ゲーム全体で共有するもの。</summary>
public sealed class Game : IDisposable
{
    public GameProgress Progress { get; }
    public string ProgressPath { get; }
    public Sfx Sfx { get; }

    /// <summary>この PC の調査結果 (調べるまでは作者の PC の控え)。</summary>
    public MachineSnapshot Machine { get; private set; }
    public string MachinePath { get; }

    /// <summary>台詞の差し込み値。</summary>
    public MachineFacts Facts { get; private set; }
    public Scene Current { get; private set; }
    private Scene? _next;

    public double Fade { get; private set; }
    private int _fadeDir;

    /// <summary>自動撮影・テスト中は音を鳴らさず、保存もしない。</summary>
    public bool Headless { get; init; }

    public event Action? ExitRequested;

    public Game(GameProgress progress, string progressPath, MachineSnapshot machine, string machinePath, bool headless = false)
    {
        Progress = progress;
        ProgressPath = progressPath;
        Machine = machine;
        MachinePath = machinePath;
        Facts = new MachineFacts(machine);
        Headless = headless;
        Sfx = new Sfx { Muted = progress.Muted || headless };
        Current = new Scenes.TitleScene(this);
    }

    /// <summary>実機ラボで調べ直した結果を反映して保存する (実験の結果は引き継ぐ)。</summary>
    public void UpdateMachine(MachineSnapshot m)
    {
        if (!Machine.IsBundled)
            foreach (var (k, v) in Machine.Experiments)
                if (!m.Experiments.ContainsKey(k)) m.Experiments[k] = v;
        Machine = m;
        Facts = new MachineFacts(m);
        if (!Headless) m.Save(MachinePath);
    }

    /// <summary>実験 1 つの結果を記録する。</summary>
    public void RecordExperiment(string id, List<string> lines)
    {
        Machine.Experiments[id] = lines;
        Facts = new MachineFacts(Machine);
        if (!Headless && !Machine.IsBundled) Machine.Save(MachinePath);
    }
    public void Go(Scene next, bool fade = true)
    {
        if (!fade || Headless)
        {
            Current.Leave();
            Current = next;
            return;
        }
        _next = next;
        _fadeDir = 1;
    }

    public void Update(double dt)
    {
        if (_fadeDir != 0)
        {
            Fade += _fadeDir * dt * 4;
            if (_fadeDir > 0 && Fade >= 1)
            {
                Fade = 1;
                Current.Leave();
                Current = _next!;
                _next = null;
                _fadeDir = -1;
            }
            else if (_fadeDir < 0 && Fade <= 0)
            {
                Fade = 0;
                _fadeDir = 0;
            }
        }
        Current.Update(dt);
    }

    public bool Fading => _fadeDir != 0;

    public void Draw(PixelCanvas c)
    {
        Current.Draw(c);
        if (Fade > 0) c.Dither(0, 0, PixelCanvas.W, PixelCanvas.H, 0, (int)Math.Ceiling(Fade * 4));
    }

    public void ToggleMute()
    {
        Progress.Muted = !Progress.Muted;
        Sfx.Muted = Progress.Muted || Headless;
        Save();
    }

    public void Save()
    {
        if (!Headless) Progress.Save(ProgressPath);
    }

    public void Exit() => ExitRequested?.Invoke();

    public void Dispose() => Sfx.Dispose();
}

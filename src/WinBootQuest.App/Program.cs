using WinBootQuest.App.Engine;
using WinBootQuest.Core.Game;
using WinBootQuest.Core.Lab;

namespace WinBootQuest.App;

internal static class Program
{
    /// <summary>
    /// 起動。引数:
    ///   --shots &lt;フォルダ&gt;   全画面を PNG に書き出して終了 (窓は開かず、この PC も調べない)
    /// </summary>
    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        var shots = Array.IndexOf(args, "--shots");
        if (shots >= 0 && shots + 1 < args.Length)
        {
            var bundled = MachineSnapshot.Bundled();
            bundled.Modules = [.. NativeProbe.OwnModules()];
            Shots.Run(Path.GetFullPath(args[shots + 1]), bundled);
            return 0;
        }

        var progressPath = GameProgress.DefaultPath;
        var machinePath = MachineSnapshot.DefaultPath;
        var machine = MachineSnapshot.LoadOrBundled(machinePath);
        // 「このゲームのプロセスの DLL」は、いま動いているこのゲーム自身から読む
        machine.Modules = [.. NativeProbe.OwnModules()];
        using var game = new Game(GameProgress.Load(progressPath), progressPath, machine, machinePath);
        Application.Run(new GameForm(game));
        return 0;
    }
}

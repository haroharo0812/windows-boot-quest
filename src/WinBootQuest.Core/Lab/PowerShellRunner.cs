using System.Diagnostics;
using System.Text;

namespace WinBootQuest.Core.Lab;

/// <summary>PowerShell で 1 回スクリプトを流した結果。</summary>
public sealed record RunResult(int ExitCode, string Output, string Error, double Seconds, bool TimedOut);

/// <summary>
/// Windows PowerShell 5.1 (どの Windows 10/11 にもある) に、スクリプトを -EncodedCommand で渡して実行する。
/// 一時ファイルは作らない。出力は UTF-8 で受け取る (スクリプト側で [Console]::OutputEncoding を UTF-8 にしている)。
/// </summary>
public static class PowerShellRunner
{
    public static string Exe =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "WindowsPowerShell", "v1.0", "powershell.exe");

    public static bool IsAvailable() => OperatingSystem.IsWindows() && File.Exists(Exe);

    /// <summary>-EncodedCommand に渡す形 (UTF-16LE を Base64)。</summary>
    public static string Encode(string script) =>
        Convert.ToBase64String(Encoding.Unicode.GetBytes(script.Replace("\r\n", "\n")));

    public static RunResult Run(string script, int timeoutMs = 120_000)
    {
        var psi = new ProcessStartInfo(Exe)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = new UTF8Encoding(false),
            StandardErrorEncoding = new UTF8Encoding(false),
        };
        foreach (var a in new[] { "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-EncodedCommand", Encode(script) })
            psi.ArgumentList.Add(a);

        var sw = Stopwatch.StartNew();
        using var p = new Process { StartInfo = psi };
        var output = new StringBuilder();
        var error = new StringBuilder();
        p.OutputDataReceived += (_, e) => { if (e.Data is not null) lock (output) output.Append(e.Data).Append('\n'); };
        p.ErrorDataReceived += (_, e) => { if (e.Data is not null) lock (error) error.Append(e.Data).Append('\n'); };
        p.Start();
        p.BeginOutputReadLine();
        p.BeginErrorReadLine();
        var exited = p.WaitForExit(timeoutMs);
        if (!exited)
        {
            try { p.Kill(entireProcessTree: true); } catch { /* 終了済み */ }
        }
        else p.WaitForExit();
        sw.Stop();
        string o, e2;
        lock (output) o = output.ToString();
        lock (error) e2 = error.ToString();
        return new RunResult(exited ? p.ExitCode : -1, o, e2, sw.Elapsed.TotalSeconds, !exited);
    }
}

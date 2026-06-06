using System.Diagnostics;

namespace Dall.App.Helpers;

public class ProcessRunner
{

    public static async Task<ProcessResult> RunAsync(
        string fileName,
        string arguments,
        Action<string>? onOutputLine = null,
        Action<string>? onErrorLine = null,
        CancellationToken cancellationToken = default)
    {
        var stdoutLines = new List<string>();
        var stderrLines = new List<string>();

        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            },
            EnableRaisingEvents = true
        };

        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data is not null)
            {
                stdoutLines.Add(e.Data);
                onOutputLine?.Invoke(e.Data);
            }
        };

        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is not null)
            {
                stderrLines.Add(e.Data);
                onErrorLine?.Invoke(e.Data);
            }
        };

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        await using var registration = cancellationToken.Register(() =>
        {
            try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
            catch {  }
        });

        await process.WaitForExitAsync(cancellationToken);

        return new ProcessResult
        {
            ExitCode = process.ExitCode,
            StdOut = stdoutLines,
            StdErr = stderrLines
        };
    }
}

public class ProcessResult
{
    public int ExitCode { get; set; }
    public List<string> StdOut { get; set; } = [];
    public List<string> StdErr { get; set; } = [];
    public bool Success => ExitCode == 0;
}

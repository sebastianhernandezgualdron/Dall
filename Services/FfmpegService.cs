using Dall.App.Helpers;

namespace Dall.App.Services;

public class FfmpegService : IFfmpegService
{
    private readonly IDependencyService _deps;

    public FfmpegService(IDependencyService deps)
    {
        _deps = deps;
    }

    public async Task<bool> IsAvailableAsync()
    {
        try
        {
            var ffmpeg = _deps.GetFfmpegPath();
            var result = await ProcessRunner.RunAsync(ffmpeg, "-version");
            return result.Success;
        }
        catch
        {
            return false;
        }
    }

    public async Task ConvertAsync(
        string inputPath,
        string outputPath,
        IProgress<double>? progress = null,
        CancellationToken ct = default)
    {
        var ffmpeg = _deps.GetFfmpegPath();

        // Primero obtener la duración total para calcular progreso
        var probeResult = await ProcessRunner.RunAsync(
            ffmpeg,
            $"-i \"{inputPath}\" -hide_banner",
            cancellationToken: ct);

        double totalSeconds = 0;
        foreach (var line in probeResult.StdErr) // ffmpeg imprime info en stderr
        {
            if (line.Contains("Duration:"))
            {
                var match = System.Text.RegularExpressions.Regex.Match(line, @"Duration:\s*(\d+):(\d+):(\d+)\.(\d+)");
                if (match.Success)
                {
                    totalSeconds = int.Parse(match.Groups[1].Value) * 3600
                                 + int.Parse(match.Groups[2].Value) * 60
                                 + int.Parse(match.Groups[3].Value)
                                 + double.Parse($"0.{match.Groups[4].Value}");
                }
                break;
            }
        }

        // Ejecutar conversión
        var args = $"-i \"{inputPath}\" -y -progress pipe:1 \"{outputPath}\"";
        await ProcessRunner.RunAsync(
            ffmpeg,
            args,
            onOutputLine: line =>
            {
                // ffmpeg -progress pipe:1 imprime "out_time_ms=123456"
                if (totalSeconds > 0 && line.StartsWith("out_time_ms="))
                {
                    if (long.TryParse(line.AsSpan("out_time_ms=".Length), out var microseconds))
                    {
                        var seconds = microseconds / 1_000_000.0;
                        var pct = Math.Min(100, (seconds / totalSeconds) * 100);
                        progress?.Report(pct);
                    }
                }
            },
            cancellationToken: ct);

        progress?.Report(100);
    }
}

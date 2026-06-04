using System.Text.RegularExpressions;
using Dall.App.Helpers;
using Dall.App.Models;

namespace Dall.App.Services;

public partial class YtDlpService : IYtDlpService
{
    private readonly IDependencyService _deps;

    public YtDlpService(IDependencyService deps)
    {
        _deps = deps;
    }

    public async Task<string> GetTitleAsync(string url, CancellationToken ct = default)
    {
        var ytDlp = _deps.GetYtDlpPath();
        var result = await ProcessRunner.RunAsync(
            ytDlp,
            $"--get-title --no-warnings \"{url}\"",
            cancellationToken: ct);

        if (!result.Success || result.StdOut.Count == 0)
            throw new Exception($"No se pudo obtener el título: {string.Join('\n', result.StdErr)}");

        return result.StdOut[0].Trim();
    }

    public async Task<DownloadItem> DownloadAsync(
        string url,
        string outputFolder,
        IProgress<DownloadItem> progress,
        CancellationToken ct = default)
    {
        var ytDlp = _deps.GetYtDlpPath();
        var ffmpeg = _deps.GetFfmpegPath();

        var item = new DownloadItem
        {
            Url = url,
            Status = DownloadStatus.Downloading,
            OutputPath = outputFolder
        };

        // Intentar obtener título primero
        try
        {
            item.Title = await GetTitleAsync(url, ct);
        }
        catch
        {
            item.Title = LocalizationService.GetString("Download.Downloading", "Descargando...");
        }

        progress.Report(item);

        // Argumentos: formato original, merge con ffmpeg si es necesario
        var ffmpegLocation = Path.GetDirectoryName(ffmpeg) ?? "";
        var outputTemplate = Path.Combine(outputFolder, "%(title)s.%(ext)s");

        var args = $"--newline --no-warnings " +
                   $"-o \"{outputTemplate}\" " +
                   (string.IsNullOrEmpty(ffmpegLocation) ? "" : $"--ffmpeg-location \"{ffmpegLocation}\" ") +
                   $"\"{url}\"";

        var result = await ProcessRunner.RunAsync(
            ytDlp,
            args,
            onOutputLine: line => ParseProgressLine(line, item, progress),
            onErrorLine: line => { /* yt-dlp usa stderr para warnings */ },
            cancellationToken: ct);

        if (result.Success)
        {
            item.Status = DownloadStatus.Completed;
            item.ProgressPercent = 100;
            item.CompletedAt = DateTime.Now;

            // Intentar determinar el archivo descargado desde la salida
            var mergerLine = result.StdOut
                .LastOrDefault(l => l.Contains("[Merger]") || l.Contains("[download]") && l.Contains("Destination:"));
            if (mergerLine != null)
            {
                var dest = mergerLine.Split("Destination:").LastOrDefault()?.Trim();
                if (!string.IsNullOrEmpty(dest))
                    item.FileName = Path.GetFileName(dest);
            }
        }
        else
        {
            item.Status = DownloadStatus.Failed;
            item.ErrorMessage = string.Join('\n', result.StdErr);
        }

        progress.Report(item);
        return item;
    }

    private static void ParseProgressLine(string line, DownloadItem item, IProgress<DownloadItem> progress)
    {
        // yt-dlp con --newline imprime líneas como:
        // [download]  45.2% of  150.00MiB at  12.50MiB/s ETA 00:06
        if (!line.Contains("[download]")) return;

        // Parsear porcentaje
        var percentMatch = PercentRegex().Match(line);
        if (percentMatch.Success && double.TryParse(percentMatch.Groups[1].Value, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var pct))
        {
            item.ProgressPercent = pct;
        }

        // Parsear velocidad
        var speedMatch = SpeedRegex().Match(line);
        if (speedMatch.Success)
        {
            item.Speed = speedMatch.Groups[1].Value;
        }

        // Parsear ETA
        var etaMatch = EtaRegex().Match(line);
        if (etaMatch.Success)
        {
            item.Eta = etaMatch.Groups[1].Value;
        }

        // Parsear destino / nombre del archivo
        if (line.Contains("Destination:"))
        {
            var dest = line.Split("Destination:").Last().Trim();
            item.FileName = Path.GetFileName(dest);
            item.Extension = Path.GetExtension(dest).TrimStart('.');
        }

        progress.Report(item);
    }

    [GeneratedRegex(@"(\d+\.?\d*)%")]
    private static partial Regex PercentRegex();

    [GeneratedRegex(@"at\s+(\S+/s)")]
    private static partial Regex SpeedRegex();

    [GeneratedRegex(@"ETA\s+(\S+)")]
    private static partial Regex EtaRegex();
}

using System.Text.Json;
using System.Text.RegularExpressions;
using Dall.App.Helpers;
using Dall.App.Models;

namespace Dall.App.Services;

public partial class YtDlpService : IYtDlpService
{
    private static readonly string[] CookieBrowsers = ["chrome", "edge", "firefox", "brave", "opera", "opera_gx"];

    private readonly IDependencyService _deps;
    private string? _lastWorkingCookieBrowser;

    public YtDlpService(IDependencyService deps)
    {
        _deps = deps;
    }

    public async Task<string> GetTitleAsync(string url, CancellationToken ct = default)
    {
        var ytDlp = _deps.GetYtDlpPath();
        var result = await RunYtDlpWithCookieFallbackAsync(
            ytDlp,
            cookieArgs => $"{cookieArgs}--get-title --no-playlist --no-warnings \"{url}\"",
            r => r.Success && r.StdOut.Count > 0,
            cancellationToken: ct);

        if (!result.Success || result.StdOut.Count == 0)
            throw new Exception($"No se pudo obtener el título: {string.Join('\n', result.StdErr)}");

        return result.StdOut[0].Trim();
    }

    public async Task<MediaInfo> GetMediaInfoAsync(string url, CancellationToken ct = default)
    {
        var ytDlp = _deps.GetYtDlpPath();

        var result = await RunYtDlpWithCookieFallbackAsync(
            ytDlp,
            cookieArgs => $"{cookieArgs}--ignore-errors --no-abort-on-error --dump-single-json --no-playlist --no-download --no-warnings \"{url}\"",
            r => r.StdOut.Count > 0,
            cancellationToken: ct);

        if (result.StdOut.Count == 0)
            throw new Exception($"No se pudo obtener información: {string.Join('\n', result.StdErr)}");

        var json = result.StdOut[0];

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var info = new MediaInfo();

            if (root.TryGetProperty("title", out var titleProp))
                info.Title = titleProp.GetString() ?? "Unknown";

            if (root.TryGetProperty("thumbnail", out var thumbProp))
                info.ThumbnailUrl = thumbProp.GetString();

            if (root.TryGetProperty("duration", out var durationProp) && durationProp.ValueKind == JsonValueKind.Number)
            {
                var seconds = durationProp.GetDouble();
                info.Duration = TimeSpan.FromSeconds(seconds);
            }

            if (root.TryGetProperty("uploader", out var uploaderProp))
                info.Uploader = uploaderProp.GetString() ?? "";

            if (root.TryGetProperty("entries", out var entriesProp) && entriesProp.ValueKind == JsonValueKind.Array)
            {
                info.IsPlaylist = true;
                info.Kind = MediaKind.Playlist;
            }
            else
            {
                info.Kind = MediaKind.Video;

                if (root.TryGetProperty("ext", out var extProp))
                {
                    var ext = extProp.GetString()?.ToLowerInvariant() ?? "";
                    if (ext == "gif")
                        info.Kind = MediaKind.Gif;
                    else if (ext is "jpg" or "jpeg" or "png" or "webp" or "bmp" or "svg" or "avif" or "heic" or "tiff")
                        info.Kind = MediaKind.Image;
                }

                string extractor = "";
                if (root.TryGetProperty("extractor", out var extractorProp))
                    extractor = extractorProp.GetString()?.ToLowerInvariant() ?? "";

                if (info.Kind == MediaKind.Video)
                {
                    if (extractor.Contains("gif") || extractor.Contains("tenor") || extractor.Contains("giphy"))
                        info.Kind = MediaKind.Gif;
                }

                if (info.Kind == MediaKind.Video)
                {
                    if (extractor.Contains("soundcloud") || extractor.Contains("bandcamp") || extractor.Contains("spotify"))
                        info.Kind = MediaKind.AudioOnly;
                }

                if (info.Kind == MediaKind.Video &&
                    (extractor.Contains("twitter") || extractor.Contains("x.com") || extractor.Contains("reddit") || extractor.Contains("imgur")))
                {
                    bool hasAudio = false;
                    if (root.TryGetProperty("formats", out var formatsProp) && formatsProp.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var fmt in formatsProp.EnumerateArray())
                        {
                            if (fmt.TryGetProperty("acodec", out var acodecProp) && acodecProp.ValueKind == JsonValueKind.String)
                            {
                                var acodec = acodecProp.GetString();
                                if (!string.IsNullOrEmpty(acodec) && acodec != "none")
                                {
                                    hasAudio = true;
                                    break;
                                }
                            }
                            if (fmt.TryGetProperty("audio_ext", out var audioExtProp) && audioExtProp.ValueKind == JsonValueKind.String)
                            {
                                var audioExt = audioExtProp.GetString();
                                if (!string.IsNullOrEmpty(audioExt) && audioExt != "none")
                                {
                                    hasAudio = true;
                                    break;
                                }
                            }
                        }
                    }

                    if (!hasAudio)
                        info.Kind = MediaKind.Gif;
                }
            }

            return info;
        }
        catch (JsonException ex)
        {
            throw new Exception($"Error al parsear información: {ex.Message}");
        }
    }

    public async Task<PlaylistInfo> GetPlaylistInfoAsync(string url, CancellationToken ct = default)
    {
        var ytDlp = _deps.GetYtDlpPath();

        var result = await RunYtDlpWithCookieFallbackAsync(
            ytDlp,
            cookieArgs => $"{cookieArgs}--ignore-errors --no-abort-on-error --dump-single-json --flat-playlist --playlist-end 200 --no-download --no-warnings \"{url}\"",
            r => r.StdOut.Count > 0,
            cancellationToken: ct);

        if (result.StdOut.Count == 0)
            throw new Exception($"No se pudo obtener la playlist: {string.Join('\n', result.StdErr)}");

        // Primera línea: metadata de la playlist
        var firstJson = result.StdOut[0];
        var playlistInfo = new PlaylistInfo();

        try
        {
            using var doc = JsonDocument.Parse(firstJson);
            var root = doc.RootElement;

            if (root.TryGetProperty("title", out var titleProp))
                playlistInfo.Title = titleProp.GetString() ?? "Playlist";

            if (root.TryGetProperty("entries", out var entriesProp) && entriesProp.ValueKind == JsonValueKind.Array)
            {
                foreach (var entry in entriesProp.EnumerateArray())
                {
                    var video = new PlaylistVideo
                    {
                        Title = entry.TryGetProperty("title", out var t) ? t.GetString() ?? "Unknown" : "Unknown",
                        Url = entry.TryGetProperty("url", out var u) ? u.GetString() ?? "" : ""
                    };

                    if (string.IsNullOrEmpty(video.Url) && entry.TryGetProperty("webpage_url", out var wpu))
                        video.Url = wpu.GetString() ?? "";
                    if (string.IsNullOrEmpty(video.Url) && entry.TryGetProperty("id", out var id))
                        video.Url = $"https://www.youtube.com/watch?v={id.GetString()}";

                    if (entry.TryGetProperty("duration", out var dur) && dur.ValueKind == JsonValueKind.Number)
                        video.Duration = TimeSpan.FromSeconds(dur.GetDouble());

                    playlistInfo.Videos.Add(video);
                }
            }

            playlistInfo.Count = playlistInfo.Videos.Count;
            return playlistInfo;
        }
        catch (JsonException ex)
        {
            throw new Exception($"Error al parsear playlist: {ex.Message}");
        }
    }

    public async Task<DownloadItem> DownloadAsync(
        string url,
        string outputFolder,
        IProgress<DownloadItem> progress,
        CancellationToken ct = default,
        DownloadOptions? options = null)
    {
        var ytDlp = _deps.GetYtDlpPath();
        var ffmpeg = _deps.GetFfmpegPath();

        var item = new DownloadItem
        {
            Url = url,
            Status = DownloadStatus.Downloading,
            OutputPath = outputFolder
        };

        try
        {
            item.Title = await GetTitleAsync(url, ct);
        }
        catch
        {
            item.Title = LocalizationService.GetString("Download.Downloading", "Descargando...");
        }

        progress.Report(item);

        var formatArgs = options?.FormatSelection switch
        {
            "1080p" => "-f bestvideo[height<=1080]+bestaudio/best --merge-output-format mp4 --remux-video mp4",
            "720p" => "-f bestvideo[height<=720]+bestaudio/best --merge-output-format mp4 --remux-video mp4",
            "audio" => "-f bestaudio/best -x --audio-format mp3 --audio-quality 0",
            "mp4" => "-f best --recode-video mp4",
            "gif" => "-f best --recode-video gif",
            "image" => "-f b[ext=jpg]/b[ext=png]/b[ext=webp]/b --recode-video webp",
            _ => "-f bestvideo+bestaudio/best --merge-output-format mp4 --remux-video mp4"
        };

        var isTrim = options is { EnableTimeRange: true, StartTime: not null, EndTime: not null };
        TimeSpan? clipDuration = null;
        var sectionArgs = "";
        var sectionFileSuffix = "";

        if (isTrim)
        {
            var startTs = options!.StartTime!.Value;
            var endTs = options.EndTime!.Value;
            clipDuration = endTs - startTs;
            var startStr = FormatTimeSpanForYtDlp(startTs);
            var endStr = FormatTimeSpanForYtDlp(endTs);

            sectionArgs = $"--download-sections \"*{startStr}-{endStr}\" ";
            sectionFileSuffix = $" [{FormatTimeSpanForFileName(startTs)}-{FormatTimeSpanForFileName(endTs)}]";
        }

        var supportsThumbnailAndMetadata = options?.FormatSelection is not ("gif" or "image");
        var chapterArgs = isTrim ? "--no-embed-chapters " : "";
        var downloaderArgs = isTrim ? "--downloader-args \"ffmpeg:-avoid_negative_ts make_zero\" " : "";
        var ffmpegLocation = Path.GetDirectoryName(ffmpeg) ?? "";
        var outputTemplate = Path.Combine(outputFolder, $"%(title)s{sectionFileSuffix}.%(ext)s");

        Task<ProcessResult> ExecuteDownloadAsync(bool embedThumbnail)
        {
            var thumbArgs = (!isTrim && supportsThumbnailAndMetadata && embedThumbnail) ? "--embed-thumbnail " : "";
            var metadataArgs = supportsThumbnailAndMetadata ? "--add-metadata " : "";

            return RunYtDlpWithCookieFallbackAsync(
                ytDlp,
                cookieArgs => $"--newline --no-warnings --no-playlist {thumbArgs}{chapterArgs}{metadataArgs}" +
                              cookieArgs +
                              sectionArgs +
                              downloaderArgs +
                              $"{formatArgs} " +
                              $"-o \"{outputTemplate}\" " +
                              (string.IsNullOrEmpty(ffmpegLocation) ? "" : $"--ffmpeg-location \"{ffmpegLocation}\" ") +
                              $"\"{url}\"",
                r => r.Success,
                onOutputLine: line => ParseProgressLine(line, item, progress, clipDuration),
                onErrorLine: line => ParseProgressLine(line, item, progress, clipDuration),
                cancellationToken: ct);
        }

        var result = await ExecuteDownloadAsync(embedThumbnail: true);

        if (!result.Success &&
            !ct.IsCancellationRequested &&
            !isTrim &&
            supportsThumbnailAndMetadata &&
            IsThumbnailEmbedUnsupportedError(result))
        {
            result = await ExecuteDownloadAsync(embedThumbnail: false);
        }

        if (ct.IsCancellationRequested)
        {
            item.Status = DownloadStatus.Cancelled;
            progress.Report(item);
            ct.ThrowIfCancellationRequested();
        }

        if (result.Success)
        {
            item.Status = DownloadStatus.Completed;
            item.ProgressPercent = 100;
            item.Speed = "";
            item.Eta = "";
            item.CompletedAt = DateTime.Now;

            var mergerLine = result.StdOut
                .LastOrDefault(l => l.Contains("[Merger]") || l.Contains("[download]") && l.Contains("Destination:"));
            if (mergerLine != null)
            {
                var dest = mergerLine.Split("Destination:").LastOrDefault()?.Trim();
                if (!string.IsNullOrEmpty(dest))
                    item.FileName = Path.GetFileName(dest);
            }

            progress.Report(item);
            return item;
        }

        item.Status = DownloadStatus.Failed;
        var cleanErr = string.Join('\n', result.StdErr.Where(l => !string.IsNullOrWhiteSpace(l) && !l.StartsWith("frame=") && !l.StartsWith("size=")));
        if (string.IsNullOrWhiteSpace(cleanErr))
            cleanErr = string.Join('\n', result.StdErr.TakeLast(5));
        if (string.IsNullOrWhiteSpace(cleanErr))
            cleanErr = "Error desconocido al descargar.";
        item.ErrorMessage = cleanErr;
        progress.Report(item);
        throw new InvalidOperationException(cleanErr);
    }

    private async Task<ProcessResult> RunYtDlpWithCookieFallbackAsync(
        string ytDlp,
        Func<string, string> buildArgs,
        Func<ProcessResult, bool> isSuccess,
        Action<string>? onOutputLine = null,
        Action<string>? onErrorLine = null,
        CancellationToken cancellationToken = default)
    {
        ProcessResult? lastResult = null;

        foreach (var browser in GetCookieCandidates())
        {
            var cookieArgs = browser is null ? string.Empty : $"--cookies-from-browser {browser} ";
            var result = await ProcessRunner.RunAsync(
                ytDlp,
                buildArgs(cookieArgs),
                onOutputLine,
                onErrorLine,
                cancellationToken);

            if (isSuccess(result))
            {
                _lastWorkingCookieBrowser = browser;
                return result;
            }

            lastResult = result;

            if (cancellationToken.IsCancellationRequested || !ShouldRetryWithCookies(result))
            {
                return result;
            }
        }

        return lastResult ?? new ProcessResult();
    }

    private static bool IsThumbnailEmbedUnsupportedError(ProcessResult result)
    {
        return result.StdErr.Any(line =>
            line.Contains("Supported filetypes for thumbnail embedding", StringComparison.OrdinalIgnoreCase));
    }

    private static bool ShouldRetryWithCookies(ProcessResult result)
    {
        if (result.StdErr.Count == 0) return false;
        var err = string.Join(' ', result.StdErr).ToLowerInvariant();
        return err.Contains("sign in") ||
               err.Contains("login") ||
               err.Contains("bot") ||
               err.Contains("private video") ||
               err.Contains("429") ||
               err.Contains("age-restricted");
    }

    private IEnumerable<string?> GetCookieCandidates()
    {
        if (!string.IsNullOrEmpty(_lastWorkingCookieBrowser))
            yield return _lastWorkingCookieBrowser;

        yield return null;

        foreach (var browser in CookieBrowsers)
        {
            if (!browser.Equals(_lastWorkingCookieBrowser, StringComparison.OrdinalIgnoreCase))
                yield return browser;
        }
    }

    private static void ParseProgressLine(string line, DownloadItem item, IProgress<DownloadItem> progress, TimeSpan? clipDuration = null)
    {
        if (string.IsNullOrWhiteSpace(line)) return;

        bool updated = false;

        // 1. Standard yt-dlp progress
        if (line.Contains("[download]"))
        {
            var percentMatch = PercentRegex().Match(line);
            if (percentMatch.Success && double.TryParse(percentMatch.Groups[1].Value, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var pct))
            {
                item.ProgressPercent = pct;
                updated = true;
            }
            var speedMatch = SpeedRegex().Match(line);
            if (speedMatch.Success)
            {
                item.Speed = speedMatch.Groups[1].Value;
                updated = true;
            }
            var etaMatch = EtaRegex().Match(line);
            if (etaMatch.Success)
            {
                item.Eta = etaMatch.Groups[1].Value;
                updated = true;
            }
            if (line.Contains("Destination:"))
            {
                var dest = line.Split("Destination:").Last().Trim();
                item.FileName = Path.GetFileName(dest);
                item.Extension = Path.GetExtension(dest).TrimStart('.');
                updated = true;
            }
        }
        // 2. FFmpeg progress during cut/stream
        else if (line.Contains("time=") || line.Contains("size="))
        {
            var timeMatch = FfmpegTimeRegex().Match(line);
            if (timeMatch.Success)
            {
                var timeStr = timeMatch.Groups[1].Value;
                if (TimeSpan.TryParse(timeStr, System.Globalization.CultureInfo.InvariantCulture, out var currentTime))
                {
                    if (clipDuration.HasValue && clipDuration.Value.TotalSeconds > 0)
                    {
                        var pct = (currentTime.TotalSeconds / clipDuration.Value.TotalSeconds) * 100.0;
                        item.ProgressPercent = Math.Clamp(Math.Round(pct, 1), 0.0, 99.0);
                        updated = true;
                    }
                }
            }

            var speedMatch = FfmpegSpeedRegex().Match(line);
            if (speedMatch.Success)
            {
                item.Speed = speedMatch.Groups[1].Value.Trim();
                updated = true;
            }
        }

        if (updated)
        {
            progress.Report(item);
        }
    }

    [GeneratedRegex(@"time=(\d{2}:\d{2}:\d{2}(?:\.\d+)?)")]
    private static partial Regex FfmpegTimeRegex();

    [GeneratedRegex(@"speed=\s*(\S+)")]
    private static partial Regex FfmpegSpeedRegex();

    [GeneratedRegex(@"(\d+\.?\d*)%")]
    private static partial Regex PercentRegex();

    [GeneratedRegex(@"at\s+(\S+/s)")]
    private static partial Regex SpeedRegex();

    [GeneratedRegex(@"ETA\s+(\S+)")]
    private static partial Regex EtaRegex();

    private static string FormatTimeSpanForYtDlp(TimeSpan t)
    {
        return $"{(int)t.TotalHours:D2}:{t.Minutes:D2}:{t.Seconds:D2}";
    }

    private static string FormatTimeSpanForFileName(TimeSpan t)
    {
        return (int)t.TotalHours > 0
            ? $"{(int)t.TotalHours:D2}h{t.Minutes:D2}m{t.Seconds:D2}s"
            : $"{t.Minutes:D2}m{t.Seconds:D2}s";
    }
}

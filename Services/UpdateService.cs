using System.Reflection;
using System.Text.Json;

namespace Dall.App.Services;

public sealed record UpdateInfo(string Version, string DownloadUrl, string ReleasePageUrl, long SizeBytes);

public sealed class UpdateService
{
    private const string ReleasesApi =
        "https://api.github.com/repos/sebastianhernandezgualdron/Dall/releases/latest";

    private static readonly TimeSpan CacheTtl = TimeSpan.FromHours(6);

    private readonly string _cacheFile;
    private readonly HttpClient _http;

    public Version CurrentVersion { get; }

    public UpdateService()
    {
        _cacheFile = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Dall", "update-cache.json");

        _http = new HttpClient();
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("Dall-Updater/1.0");
        _http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        _http.Timeout = TimeSpan.FromSeconds(15);

        var info = Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        CurrentVersion = ParseVersion(info) ?? new Version(0, 0, 0, 0);
    }

    public async Task<UpdateInfo?> CheckForUpdateAsync(CancellationToken ct = default)
    {
        if (TryReadCache(out var cached))
            return cached;

        try
        {
            using var doc = JsonDocument.Parse(await _http.GetStringAsync(ReleasesApi, ct));
            var root = doc.RootElement;

            var tag = root.GetProperty("tag_name").GetString()?.TrimStart('v', 'V');
            if (string.IsNullOrEmpty(tag)) return null;

            var latest = ParseVersion(tag);
            if (latest is null || latest <= CurrentVersion)
            {
                WriteCache(null);
                return null;
            }

            var assets = root.GetProperty("assets").EnumerateArray();
            string? downloadUrl = null;
            long size = 0;
            foreach (var asset in assets)
            {
                var name = asset.GetProperty("name").GetString();
                if (name is null || !name.EndsWith("portable.zip", StringComparison.OrdinalIgnoreCase))
                    continue;
                downloadUrl = asset.GetProperty("browser_download_url").GetString();
                size = asset.GetProperty("size").GetInt64();
                break;
            }

            if (downloadUrl is null) return null;

            var releasePage = root.GetProperty("html_url").GetString() ?? string.Empty;
            var info = new UpdateInfo(latest.ToString(), downloadUrl, releasePage, size);
            WriteCache(info);
            return info;
        }
        catch
        {
            return null;
        }
    }

    public async Task<string> DownloadAsync(
        UpdateInfo info,
        string destinationFolder,
        IProgress<double> progress,
        CancellationToken ct = default)
    {
        Directory.CreateDirectory(destinationFolder);

        var safeName = info.Version.Replace('.', '_');
        var fileName = $"Dall-update-{safeName}.zip";
        var destPath = Path.Combine(destinationFolder, fileName);

        if (File.Exists(destPath)) File.Delete(destPath);

        using var response = await _http.GetAsync(info.DownloadUrl,
            HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();

        var total = response.Content.Headers.ContentLength ?? info.SizeBytes;
        await using var src = await response.Content.ReadAsStreamAsync(ct);
        await using var dst = File.Create(destPath);

        var buffer = new byte[81920];
        long downloaded = 0;
        int read;
        var lastReport = 0.0;
        while ((read = await src.ReadAsync(buffer, ct)) > 0)
        {
            await dst.WriteAsync(buffer.AsMemory(0, read), ct);
            downloaded += read;
            if (total > 0)
            {
                var pct = downloaded * 100.0 / total;
                if (pct - lastReport >= 1.0 || pct >= 100.0)
                {
                    progress.Report(pct);
                    lastReport = pct;
                }
            }
        }

        progress.Report(100.0);
        return destPath;
    }

    private static Version? ParseVersion(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        raw = raw.Trim();
        var plus = raw.IndexOf('+');
        if (plus >= 0) raw = raw[..plus];
        var dash = raw.IndexOf('-');
        if (dash >= 0) raw = raw[..dash];

        var parts = raw.Split('.', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return null;
        if (parts.Length > 4)
        {
            Array.Resize(ref parts, 4);
        }

        for (int i = 0; i < parts.Length; i++)
        {
            var seg = parts[i];
            var digits = new string(seg.TakeWhile(char.IsDigit).ToArray());
            parts[i] = string.IsNullOrEmpty(digits) ? "0" : digits;
        }

        return Version.Parse(string.Join('.', parts));
    }

    private bool TryReadCache(out UpdateInfo? info)
    {
        info = null;
        try
        {
            if (!File.Exists(_cacheFile)) return false;
            var json = File.ReadAllText(_cacheFile);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (!root.TryGetProperty("timestamp", out var ts)) return false;
            var stamp = ts.GetDateTime();
            if (DateTime.UtcNow - stamp > CacheTtl) return false;
            if (!root.TryGetProperty("update", out var upd)) return false;
            if (upd.ValueKind == JsonValueKind.Null) return true;

            info = new UpdateInfo(
                upd.GetProperty("version").GetString() ?? "",
                upd.GetProperty("downloadUrl").GetString() ?? "",
                upd.GetProperty("releasePageUrl").GetString() ?? "",
                upd.TryGetProperty("sizeBytes", out var s) ? s.GetInt64() : 0);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private void WriteCache(UpdateInfo? info)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_cacheFile)!);
            using var stream = File.Create(_cacheFile);
            using var writer = new Utf8JsonWriter(stream);
            writer.WriteStartObject();
            writer.WriteString("timestamp", DateTime.UtcNow);
            writer.WritePropertyName("update");
            if (info is null)
            {
                writer.WriteNullValue();
            }
            else
            {
                writer.WriteStartObject();
                writer.WriteString("version", info.Version);
                writer.WriteString("downloadUrl", info.DownloadUrl);
                writer.WriteString("releasePageUrl", info.ReleasePageUrl);
                writer.WriteNumber("sizeBytes", info.SizeBytes);
                writer.WriteEndObject();
            }
            writer.WriteEndObject();
        }
        catch
        {
        }
    }
}

using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using Dall.App.Helpers;
using Dall.App.Models;

namespace Dall.App.Services;

public class DependencyService : IDependencyService
{
    private static string AppBinFolder => Path.Combine(AppExeDirectory, "bin");

    private static string AppExeDirectory
    {
        get
        {
            var processPath = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(processPath))
                return Path.GetDirectoryName(processPath)!;

            var entryAssembly = Assembly.GetEntryAssembly()?.Location;
            if (!string.IsNullOrEmpty(entryAssembly))
                return Path.GetDirectoryName(entryAssembly)!;

            return AppContext.BaseDirectory;
        }
    }

    public string GetYtDlpPath()
    {
        var localPath = GetLocalBinaryPath("yt-dlp");
        if (File.Exists(localPath))
            return localPath;

        var pathResult = FindInPath("yt-dlp");
        if (pathResult != null)
            return pathResult;

        throw new FileNotFoundException(
            "yt-dlp no encontrado.");
    }

    public string GetFfmpegPath()
    {
        var localPath = GetLocalBinaryPath("ffmpeg");
        if (File.Exists(localPath))
            return localPath;

        var pathResult = FindInPath("ffmpeg");
        if (pathResult != null)
            return pathResult;

        throw new FileNotFoundException(
            "ffmpeg no encontrado.");
    }

    public async Task<DependencyStatus> CheckDependenciesAsync()
    {
        var status = new DependencyStatus();


        var localYtDlp = GetLocalBinaryPath("yt-dlp");
        if (File.Exists(localYtDlp))
        {
            status.YtDlpPath = localYtDlp;
            status.YtDlpIsSystem = false;
            try
            {
                var ytResult = await ProcessRunner.RunAsync(localYtDlp, "--version");
                status.YtDlpAvailable = ytResult.Success;
            }
            catch { status.YtDlpAvailable = false; }
        }
        else
        {
            var pathYtDlp = FindInPath("yt-dlp");
            if (pathYtDlp != null)
            {
                status.YtDlpPath = pathYtDlp;
                status.YtDlpIsSystem = true;
                try
                {
                    var ytResult = await ProcessRunner.RunAsync(pathYtDlp, "--version");
                    status.YtDlpAvailable = ytResult.Success;
                }
                catch { status.YtDlpAvailable = false; }
            }
            else
            {
                status.YtDlpAvailable = false;
            }
        }

        var localFfmpeg = GetLocalBinaryPath("ffmpeg");
        if (File.Exists(localFfmpeg))
        {
            status.FfmpegPath = localFfmpeg;
            status.FfmpegIsSystem = false;
            try
            {
                var ffResult = await ProcessRunner.RunAsync(localFfmpeg, "-version");
                status.FfmpegAvailable = ffResult.Success;
            }
            catch { status.FfmpegAvailable = false; }
        }
        else
        {
            var pathFfmpeg = FindInPath("ffmpeg");
            if (pathFfmpeg != null)
            {
                status.FfmpegPath = pathFfmpeg;
                status.FfmpegIsSystem = true;
                try
                {
                    var ffResult = await ProcessRunner.RunAsync(pathFfmpeg, "-version");
                    status.FfmpegAvailable = ffResult.Success;
                }
                catch { status.FfmpegAvailable = false; }
            }
            else
            {
                status.FfmpegAvailable = false;
            }
        }

     
        if (status.YtDlpAvailable)
        {
            try
            {
                status.YtDlpNeedsUpdate = await IsYtDlpOutdatedAsync(status.YtDlpPath);
            }
            catch
            {
                status.YtDlpNeedsUpdate = false;
            }
        }

        return status;
    }

    public async Task<DependencyStatus> InstallMissingDependenciesAsync(
        bool installYtDlp,
        bool installFfmpeg,
        IProgress<DependencyInstallProgress> progress,
        CancellationToken ct = default)
    {
        var installer = new DependencyInstallerService(AppBinFolder);

        if (installYtDlp)
        {
            await installer.InstallYtDlpAsync(progress, ct);
        }

        if (installFfmpeg)
        {
            await installer.InstallFfmpegAsync(progress, ct);
        }

        return await CheckDependenciesAsync();
    }

    private static async Task<bool> IsYtDlpOutdatedAsync(string ytDlpPath)
    {

        var localResult = await ProcessRunner.RunAsync(ytDlpPath, "--version");
        if (!localResult.Success || localResult.StdOut.Count == 0)
            return false;

        var localVersion = localResult.StdOut[0].Trim();

        try
        {
            using var client = new HttpClient();
            client.DefaultRequestHeaders.Add("User-Agent", "Dall-App/1.0");
            client.Timeout = TimeSpan.FromSeconds(5);

            var response = await client.GetStringAsync("https://api.github.com/repos/yt-dlp/yt-dlp/releases/latest");
            using var doc = JsonDocument.Parse(response);
            var latestVersion = doc.RootElement.GetProperty("tag_name").GetString();

            return latestVersion != null && !string.Equals(localVersion, latestVersion, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private static string GetLocalBinaryPath(string name)
    {
        var ext = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? ".exe" : "";
        return Path.Combine(AppBinFolder, name + ext);
    }

    private static string? FindInPath(string executable)
    {
        var ext = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? ".exe" : "";
        var pathDirs = Environment.GetEnvironmentVariable("PATH")?.Split(Path.PathSeparator) ?? [];

        foreach (var dir in pathDirs)
        {
            var fullPath = Path.Combine(dir, executable + ext);
            if (File.Exists(fullPath))
                return fullPath;
        }

        return null;
    }
}

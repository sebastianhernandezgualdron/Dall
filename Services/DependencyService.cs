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
    private static string UserDataBinFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Dall", "bin");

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

    public static string? ResolveBinary(string name)
    {
        var ext = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? ".exe" : "";
        var fileName = name + ext;

        var appBinPath = Path.Combine(AppBinFolder, fileName);
        if (File.Exists(appBinPath))
            return appBinPath;

        var userDataBinPath = Path.Combine(UserDataBinFolder, fileName);
        if (File.Exists(userDataBinPath))
            return userDataBinPath;

        var inPath = FindInPath(name);
        if (inPath != null)
            return inPath;

        return null;
    }

    public string GetYtDlpPath()
    {
        return ResolveBinary("yt-dlp") ?? throw new FileNotFoundException("yt-dlp no encontrado.");
    }

    public string GetFfmpegPath()
    {
        return ResolveBinary("ffmpeg") ?? throw new FileNotFoundException("ffmpeg no encontrado.");
    }

    public async Task<DependencyStatus> CheckDependenciesAsync()
    {
        var status = new DependencyStatus();

        var ytDlpPath = ResolveBinary("yt-dlp");
        if (ytDlpPath != null)
        {
            status.YtDlpPath = ytDlpPath;
            status.YtDlpIsSystem = !ytDlpPath.StartsWith(AppBinFolder, StringComparison.OrdinalIgnoreCase) &&
                                   !ytDlpPath.StartsWith(UserDataBinFolder, StringComparison.OrdinalIgnoreCase);
            try
            {
                var ytResult = await ProcessRunner.RunAsync(ytDlpPath, "--version");
                status.YtDlpAvailable = ytResult.Success;
            }
            catch { status.YtDlpAvailable = false; }
        }
        else
        {
            status.YtDlpAvailable = false;
        }

        var ffmpegPath = ResolveBinary("ffmpeg");
        if (ffmpegPath != null)
        {
            status.FfmpegPath = ffmpegPath;
            status.FfmpegIsSystem = !ffmpegPath.StartsWith(AppBinFolder, StringComparison.OrdinalIgnoreCase) &&
                                    !ffmpegPath.StartsWith(UserDataBinFolder, StringComparison.OrdinalIgnoreCase);
            try
            {
                var ffResult = await ProcessRunner.RunAsync(ffmpegPath, "-version");
                status.FfmpegAvailable = ffResult.Success;
            }
            catch { status.FfmpegAvailable = false; }
        }
        else
        {
            status.FfmpegAvailable = false;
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
        var targetFolder = GetTargetBinFolder();
        var installer = new DependencyInstallerService(targetFolder);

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

    private static string GetTargetBinFolder()
    {
        try
        {
            Directory.CreateDirectory(AppBinFolder);
            var testFile = Path.Combine(AppBinFolder, ".write_test");
            File.WriteAllText(testFile, "test");
            File.Delete(testFile);
            return AppBinFolder;
        }
        catch
        {
            return UserDataBinFolder;
        }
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

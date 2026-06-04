using System.Runtime.InteropServices;
using Dall.App.Helpers;

namespace Dall.App.Services;

public class DependencyService : IDependencyService
{
    private static readonly string BinFolder = Path.Combine(AppContext.BaseDirectory, "bin");

    public DependencyService()
    {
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
            "yt-dlp no encontrado. Reinstala Dall o verifica que exista en la carpeta bin de la aplicación.");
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
            "ffmpeg no encontrado. Reinstala Dall o verifica que exista en la carpeta bin de la aplicación.");
    }

    public async Task<DependencyStatus> CheckDependenciesAsync()
    {
        var status = new DependencyStatus();

        try
        {
            status.YtDlpPath = GetYtDlpPath();
            var ytResult = await ProcessRunner.RunAsync(status.YtDlpPath, "--version");
            status.YtDlpAvailable = ytResult.Success;
        }
        catch { status.YtDlpAvailable = false; }

        try
        {
            status.FfmpegPath = GetFfmpegPath();
            var ffResult = await ProcessRunner.RunAsync(status.FfmpegPath, "-version");
            status.FfmpegAvailable = ffResult.Success;
        }
        catch { status.FfmpegAvailable = false; }

        return status;
    }

    private static string GetLocalBinaryPath(string name)
    {
        var ext = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? ".exe" : "";
        return Path.Combine(BinFolder, name + ext);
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

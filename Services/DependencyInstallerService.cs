using System.IO.Compression;
using System.Runtime.InteropServices;
using Dall.App.Helpers;
using Dall.App.Models;

namespace Dall.App.Services;

public class DependencyInstallerService
{
    private readonly string _binFolder;
    private readonly string _tempFolder;

    private const string YtDlpUrl = "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe";
    private const string FfmpegUrl = "https://github.com/BtbN/FFmpeg-Builds/releases/download/latest/ffmpeg-master-latest-win64-gpl-shared.zip";

    public DependencyInstallerService(string binFolder)
    {
        _binFolder = binFolder;
        _tempFolder = Path.Combine(Path.GetTempPath(), "DallInstaller");
    }

    public async Task InstallYtDlpAsync(IProgress<DependencyInstallProgress> progress, CancellationToken ct = default)
    {
        Directory.CreateDirectory(_binFolder);
        Directory.CreateDirectory(_tempFolder);

        var ytDlpPath = Path.Combine(_binFolder, "yt-dlp.exe");

        progress.Report(new DependencyInstallProgress
        {
            Stage = DependencyInstallStage.DownloadingYtDlp,
            Message = LocalizationService.GetString("Dependencies.DownloadingYtDlp", "Descargando yt-dlp..."),
            ProgressPercent = 0
        });

        var ytDlpTemp = Path.Combine(_tempFolder, "yt-dlp.exe");
        await DownloadFileWithProgressAsync(YtDlpUrl, ytDlpTemp, progress, 0, 40, ct);

        if (File.Exists(ytDlpPath))
            File.Delete(ytDlpPath);
        File.Move(ytDlpTemp, ytDlpPath);
    }

    public async Task InstallFfmpegAsync(IProgress<DependencyInstallProgress> progress, CancellationToken ct = default)
    {
        Directory.CreateDirectory(_binFolder);
        Directory.CreateDirectory(_tempFolder);

        progress.Report(new DependencyInstallProgress
        {
            Stage = DependencyInstallStage.DownloadingFfmpeg,
            Message = LocalizationService.GetString("Dependencies.DownloadingFfmpeg", "Descargando ffmpeg..."),
            ProgressPercent = 40
        });

        var ffmpegZip = Path.Combine(_tempFolder, "ffmpeg-win64.zip");
        await DownloadFileWithProgressAsync(FfmpegUrl, ffmpegZip, progress, 40, 80, ct);

        progress.Report(new DependencyInstallProgress
        {
            Stage = DependencyInstallStage.ExtractingFfmpeg,
            Message = LocalizationService.GetString("Dependencies.ExtractingFfmpeg", "Extrayendo ffmpeg..."),
            ProgressPercent = 80
        });

        var extractDir = Path.Combine(_tempFolder, "ffmpeg_extract");
        if (Directory.Exists(extractDir))
            Directory.Delete(extractDir, true);

        ZipFile.ExtractToDirectory(ffmpegZip, extractDir);

        var ffmpegBinDir = Directory.GetDirectories(extractDir, "bin", SearchOption.AllDirectories).FirstOrDefault();
        if (ffmpegBinDir == null)
            throw new InvalidOperationException("No se encontró la carpeta bin dentro del paquete ffmpeg descargado.");

        foreach (var file in Directory.GetFiles(ffmpegBinDir))
        {
            var destPath = Path.Combine(_binFolder, Path.GetFileName(file));
            File.Copy(file, destPath, true);
        }

        Directory.Delete(extractDir, true);
        File.Delete(ffmpegZip);
    }

    private static async Task DownloadFileWithProgressAsync(
        string url,
        string destination,
        IProgress<DependencyInstallProgress> progress,
        double minPercent,
        double maxPercent,
        CancellationToken ct)
    {
        using var client = new HttpClient();
        client.DefaultRequestHeaders.Add("User-Agent", "Dall-App/1.0");

        using var response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();

        var totalBytes = response.Content.Headers.ContentLength ?? -1L;
        using var stream = await response.Content.ReadAsStreamAsync(ct);
        await using var fileStream = new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None);

        var buffer = new byte[8192];
        long readBytes = 0;
        int bytesRead;

        while ((bytesRead = await stream.ReadAsync(buffer, ct)) > 0)
        {
            await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), ct);
            readBytes += bytesRead;

            if (totalBytes > 0)
            {
                var fileProgress = (double)readBytes / totalBytes;
                var overallPercent = minPercent + (fileProgress * (maxPercent - minPercent));
                progress.Report(new DependencyInstallProgress { ProgressPercent = overallPercent });
            }
        }
    }
}

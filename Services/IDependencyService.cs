using Dall.App.Models;

namespace Dall.App.Services;

public interface IDependencyService
{
    string GetYtDlpPath();
    string GetFfmpegPath();
    Task<DependencyStatus> CheckDependenciesAsync();

    Task<DependencyStatus> InstallMissingDependenciesAsync(
        bool installYtDlp,
        bool installFfmpeg,
        IProgress<DependencyInstallProgress> progress,
        CancellationToken ct = default);
}

public class DependencyStatus
{
    public bool YtDlpAvailable { get; set; }
    public bool FfmpegAvailable { get; set; }
    public bool YtDlpIsSystem { get; set; }
    public bool FfmpegIsSystem { get; set; }
    public bool YtDlpNeedsUpdate { get; set; }
    public string YtDlpPath { get; set; } = string.Empty;
    public string FfmpegPath { get; set; } = string.Empty;
    public bool AllAvailable => YtDlpAvailable && FfmpegAvailable;
}

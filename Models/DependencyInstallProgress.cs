namespace Dall.App.Models;

public enum DependencyInstallStage
{
    Checking,
    UsingSystemYtDlp,
    UsingSystemFfmpeg,
    UpdatingYtDlp,
    DownloadingYtDlp,
    DownloadingFfmpeg,
    ExtractingFfmpeg,
    Ready,
    Error
}

public class DependencyInstallProgress
{
    public DependencyInstallStage Stage { get; set; } = DependencyInstallStage.Checking;
    public string Message { get; set; } = string.Empty;
    public double ProgressPercent { get; set; }
    public bool IsError { get; set; }
    public string? ErrorDetails { get; set; }
}

namespace Dall.App.Services;

public interface IDependencyService
{
    /// <summary>
    /// Obtiene la ruta al ejecutable de yt-dlp.
    /// Lanza excepción si no se encuentra.
    /// </summary>
    string GetYtDlpPath();

    /// <summary>
    /// Obtiene la ruta al ejecutable de ffmpeg.
    /// Lanza excepción si no se encuentra.
    /// </summary>
    string GetFfmpegPath();

    /// <summary>
    /// Verifica si yt-dlp y ffmpeg están disponibles.
    /// </summary>
    Task<DependencyStatus> CheckDependenciesAsync();

}

public class DependencyStatus
{
    public bool YtDlpAvailable { get; set; }
    public bool FfmpegAvailable { get; set; }
    public string YtDlpPath { get; set; } = string.Empty;
    public string FfmpegPath { get; set; } = string.Empty;
    public bool AllAvailable => YtDlpAvailable && FfmpegAvailable;
}

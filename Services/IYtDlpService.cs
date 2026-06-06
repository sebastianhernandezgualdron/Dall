using Dall.App.Models;

namespace Dall.App.Services;

public interface IYtDlpService
{
    /// <summary>
    /// Obtiene el título del video/media en la URL.
    /// </summary>
    Task<string> GetTitleAsync(string url, CancellationToken ct = default);

    /// <summary>
    /// Obtiene información del media (título, thumbnail, duración, tipo) sin descargar.
    /// </summary>
    Task<MediaInfo> GetMediaInfoAsync(string url, CancellationToken ct = default);

    /// <summary>
    /// Obtiene información de una playlist (título, videos, cantidad) sin descargar.
    /// </summary>
    Task<PlaylistInfo> GetPlaylistInfoAsync(string url, CancellationToken ct = default);

    /// <summary>
    /// Descarga el media reportando progreso, con opciones de formato.
    /// </summary>
    Task<DownloadItem> DownloadAsync(
        string url,
        string outputFolder,
        IProgress<DownloadItem> progress,
        CancellationToken ct = default,
        DownloadOptions? options = null);
}

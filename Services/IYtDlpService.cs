using Dall.App.Models;

namespace Dall.App.Services;

public interface IYtDlpService
{
    /// <summary>
    /// Obtiene el título del video/media en la URL.
    /// </summary>
    Task<string> GetTitleAsync(string url, CancellationToken ct = default);

    /// <summary>
    /// Descarga el media en formato original, reportando progreso.
    /// </summary>
    Task<DownloadItem> DownloadAsync(
        string url,
        string outputFolder,
        IProgress<DownloadItem> progress,
        CancellationToken ct = default);
}

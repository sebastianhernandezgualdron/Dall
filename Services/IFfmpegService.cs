namespace Dall.App.Services;

public interface IFfmpegService
{
    /// <summary>
    /// Convierte un archivo de media a otro formato.
    /// </summary>
    Task ConvertAsync(
        string inputPath,
        string outputPath,
        IProgress<double>? progress = null,
        CancellationToken ct = default);

    /// <summary>
    /// Verifica si ffmpeg está disponible.
    /// </summary>
    Task<bool> IsAvailableAsync();
}

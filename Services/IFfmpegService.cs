namespace Dall.App.Services;

public interface IFfmpegService
{

    Task ConvertAsync(
        string inputPath,
        string outputPath,
        IProgress<double>? progress = null,
        CancellationToken ct = default);

    Task<bool> IsAvailableAsync();
}

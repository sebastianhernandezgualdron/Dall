namespace Dall.App.Models;

/// <summary>
/// Información sobre un formato de media disponible para descarga.
/// </summary>
public class MediaFormat
{
    public string FormatId { get; set; } = string.Empty;
    public string Extension { get; set; } = string.Empty;
    public string Resolution { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public MediaType Type { get; set; }

    public string DisplayName =>
        Type == MediaType.AudioOnly
            ? $"{Extension.ToUpperInvariant()} - Audio ({Note})"
            : $"{Extension.ToUpperInvariant()} - {Resolution} ({Note})";
}

public enum MediaType
{
    Video,
    AudioOnly,
    VideoOnly
}

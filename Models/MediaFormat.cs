namespace Dall.App.Models;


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

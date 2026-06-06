namespace Dall.App.Models;

public class MediaInfo
{
    public string Title { get; set; } = string.Empty;
    public string? ThumbnailUrl { get; set; }
    public TimeSpan? Duration { get; set; }
    public string DurationText => Duration?.ToString(@"mm\:ss") ?? "";
    public string Uploader { get; set; } = string.Empty;
    public MediaKind Kind { get; set; } = MediaKind.Video;
    public bool IsPlaylist { get; set; }
}

public enum MediaKind
{
    Video,
    AudioOnly,
    Gif,
    Image,
    Playlist
}

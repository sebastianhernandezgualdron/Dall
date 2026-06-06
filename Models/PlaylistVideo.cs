namespace Dall.App.Models;

/// <summary>
/// Información de un video individual dentro de una playlist.
/// </summary>
public class PlaylistVideo
{
    public string Title { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public TimeSpan? Duration { get; set; }
    public string DurationText => Duration?.ToString(@"mm\:ss") ?? "";
    public string SelectedFormat { get; set; } = string.Empty;
}

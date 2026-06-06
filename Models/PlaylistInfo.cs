namespace Dall.App.Models;

/// <summary>
/// Información sobre una playlist de YouTube.
/// </summary>
public class PlaylistInfo
{
    public string Title { get; set; } = string.Empty;
    public int Count { get; set; }
    public List<PlaylistVideo> Videos { get; set; } = new();
}

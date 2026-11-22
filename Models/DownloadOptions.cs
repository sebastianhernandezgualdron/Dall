namespace Dall.App.Models;

public class DownloadOptions
{
    public string FormatSelection { get; set; } = "best";
    public bool ExtractAudio { get; set; }
    public bool EnableTimeRange { get; set; }
    public TimeSpan? StartTime { get; set; }
    public TimeSpan? EndTime { get; set; }
}

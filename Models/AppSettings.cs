namespace Dall.App.Models;


public class AppSettings
{

    public string DownloadFolder { get; set; } = AppContext.BaseDirectory;


    public string Theme { get; set; } = "Default";


    public string Language { get; set; } = string.Empty;

}

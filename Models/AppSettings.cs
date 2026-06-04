namespace Dall.App.Models;

/// <summary>
/// Configuración persistente de la aplicación.
/// </summary>
public class AppSettings
{
    /// <summary>
    /// Carpeta donde se guardan las descargas.
    /// Por defecto: ~/Downloads/Dall
    /// </summary>
    public string DownloadFolder { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        "Downloads", "Dall");

    /// <summary>
    /// Tema de la aplicación: "Default", "Dark", "Light".
    /// </summary>
    public string Theme { get; set; } = "Default";

    /// <summary>
    /// Idioma de la aplicación. Vacío = usar idioma del sistema.
    /// </summary>
    public string Language { get; set; } = string.Empty;

    /// <summary>
    /// Máximo de descargas simultáneas.
    /// </summary>
    public int MaxConcurrentDownloads { get; set; } = 3;

}

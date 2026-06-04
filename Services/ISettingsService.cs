using Dall.App.Models;

namespace Dall.App.Services;

public interface ISettingsService
{
    /// <summary>
    /// Carga la configuración desde disco.
    /// Si no existe, retorna valores por defecto.
    /// </summary>
    AppSettings Load();

    /// <summary>
    /// Guarda la configuración a disco.
    /// </summary>
    void Save(AppSettings settings);
}

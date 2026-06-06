using Dall.App.Models;

namespace Dall.App.Services;

public interface ISettingsService
{
    event EventHandler? SettingsSaved;

    AppSettings Load();

    void Save(AppSettings settings);
}

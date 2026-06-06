using System.Text.Json;
using Dall.App.Models;

namespace Dall.App.Services;

public class SettingsService : ISettingsService
{
    private static readonly string SettingsFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Dall");

    private static readonly string SettingsFile = Path.Combine(SettingsFolder, "settings.json");

    private AppSettings? _cached;

    public event EventHandler? SettingsSaved;

    public AppSettings Load()
    {
        if (_cached != null)
            return _cached;

        if (!File.Exists(SettingsFile))
        {
            _cached = new AppSettings();
            return _cached;
        }

        try
        {
            var json = File.ReadAllText(SettingsFile);
            _cached = JsonSerializer.Deserialize(json, AppSettingsJsonContext.Default.AppSettings) ?? new AppSettings();
        }
        catch
        {
            _cached = new AppSettings();
        }

        return _cached;
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(SettingsFolder);
        var json = JsonSerializer.Serialize(settings, AppSettingsJsonContext.Default.AppSettings);
        File.WriteAllText(SettingsFile, json);
        _cached = settings;
        SettingsSaved?.Invoke(this, EventArgs.Empty);
    }
}

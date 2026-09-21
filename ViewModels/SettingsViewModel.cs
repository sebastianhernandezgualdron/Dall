using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dall.App.Models;
using Dall.App.Services;

namespace Dall.App.ViewModels;


public partial class SettingsViewModel : ViewModelBase
{
    private readonly ISettingsService _settingsService;

    [ObservableProperty]
    private string _downloadFolder = string.Empty;

    [ObservableProperty]
    private string _selectedTheme = "Default";

    public string[] AvailableThemes { get; } = ["Default", "Dark", "Light"];

    public SettingsViewModel(ISettingsService settingsService)
    {
        _settingsService = settingsService;
        LoadSettings();
    }

    private void LoadSettings()
    {
        var settings = _settingsService.Load();
        DownloadFolder = settings.DownloadFolder;
        SelectedTheme = settings.Theme;

        ApplyTheme(SelectedTheme);
    }

    private void SaveSettings()
    {
        var currentSettings = _settingsService.Load();
        var settings = new AppSettings
        {
            DownloadFolder = DownloadFolder,
            Theme = SelectedTheme,
            Language = currentSettings.Language
        };

        _settingsService.Save(settings);
        ApplyTheme(SelectedTheme);
    }

    partial void OnDownloadFolderChanged(string value) => SaveSettings();

    partial void OnSelectedThemeChanged(string value) => SaveSettings();

    private void ApplyTheme(string theme)
    {
        if(Avalonia.Application.Current != null)
        {
            Avalonia.Application.Current.RequestedThemeVariant = theme switch
            {
                "Dark" => Avalonia.Styling.ThemeVariant.Dark,
                "Light" => Avalonia.Styling.ThemeVariant.Light,
                _ => Avalonia.Styling.ThemeVariant.Default
            };
        }
    }
}

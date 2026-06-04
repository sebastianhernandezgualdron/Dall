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

    [ObservableProperty]
    private int _maxConcurrentDownloads = 3;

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
        MaxConcurrentDownloads = settings.MaxConcurrentDownloads;

        ApplyTheme(SelectedTheme);
    }

    [RelayCommand]
    private void SaveSettings()
    {
        var settings = new AppSettings
        {
            DownloadFolder = DownloadFolder,
            Theme = SelectedTheme,
            Language = _settingsService.Load().Language,
            MaxConcurrentDownloads = MaxConcurrentDownloads
        };

        _settingsService.Save(settings);
        ApplyTheme(SelectedTheme);
    }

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

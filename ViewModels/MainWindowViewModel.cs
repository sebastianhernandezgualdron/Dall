using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dall.App.Models;
using Dall.App.Services;

namespace Dall.App.ViewModels;
public partial class MainWindowViewModel : ViewModelBase
{
    private readonly ISettingsService _settingsService;
    private readonly LocalizationService _localizationService;

    [ObservableProperty]
    private ViewModelBase _currentView;

    [ObservableProperty]
    private LanguageOption _selectedLanguage;

    public DownloadViewModel DownloadVm { get; }
    public SettingsViewModel SettingsVm { get; }
    public bool IsDownloadSelected => CurrentView == DownloadVm;
    public bool IsSettingsSelected => CurrentView == SettingsVm;
    public LanguageOption[] AvailableLanguages { get; } =
    [
        new() { Code = "es", DisplayName = "ES" },
        new() { Code = "en", DisplayName = "EN" }
    ];

    public MainWindowViewModel(
        DownloadViewModel downloadVm,
        SettingsViewModel settingsVm,
        ISettingsService settingsService,
        LocalizationService localizationService)
    {
        _settingsService = settingsService;
        _localizationService = localizationService;
        DownloadVm = downloadVm;
        SettingsVm = settingsVm;
        _currentView = DownloadVm;

        var language = _localizationService.CurrentLanguage;
        _selectedLanguage = AvailableLanguages.First(option => option.Code == language);
    }

    [RelayCommand]
    private void NavigateToDownload()
    {
        DownloadVm.RefreshFiles();
        CurrentView = DownloadVm;
    }

    [RelayCommand]
    private void NavigateToSettings()
    {
        CurrentView = SettingsVm;
    }

    partial void OnCurrentViewChanged(ViewModelBase value)
    {
        OnPropertyChanged(nameof(IsDownloadSelected));
        OnPropertyChanged(nameof(IsSettingsSelected));
    }

    partial void OnSelectedLanguageChanged(LanguageOption value)
    {
        _localizationService.ApplyLanguage(value.Code);

        var settings = _settingsService.Load();
        settings.Language = value.Code;
        _settingsService.Save(settings);
    }
}

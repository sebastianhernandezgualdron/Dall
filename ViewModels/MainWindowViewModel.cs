using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dall.App.Models;
using Dall.App.Services;

namespace Dall.App.ViewModels;
public partial class MainWindowViewModel : ViewModelBase
{
    private readonly ISettingsService _settingsService;
    private readonly LocalizationService _localizationService;
    private readonly IDependencyService _dependencyService;

    [ObservableProperty]
    private ViewModelBase _currentView;

    [ObservableProperty]
    private LanguageOption _selectedLanguage;

    [ObservableProperty]
    private bool _isInstalling;

    [ObservableProperty]
    private string _installMessage = string.Empty;

    [ObservableProperty]
    private double _installProgress;

    [ObservableProperty]
    private bool _installHasError;

    public DownloadViewModel DownloadVm { get; }
    public SettingsViewModel SettingsVm { get; }
    public UpdateViewModel UpdateVm { get; }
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
        UpdateViewModel updateVm,
        ISettingsService settingsService,
        LocalizationService localizationService,
        IDependencyService dependencyService)
    {
        _settingsService = settingsService;
        _localizationService = localizationService;
        _dependencyService = dependencyService;
        DownloadVm = downloadVm;
        SettingsVm = settingsVm;
        UpdateVm = updateVm;
        _currentView = DownloadVm;

        var language = _localizationService.CurrentLanguage;
        _selectedLanguage = AvailableLanguages.First(option => option.Code == language);

        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        try
        {
            IsInstalling = true;
            InstallHasError = false;
            InstallProgress = 0;
            InstallMessage = LocalizationService.GetString("Dependencies.Checking", "Verificando dependencias...");
            var status = await _dependencyService.CheckDependenciesAsync();

            var installYtDlp = false;
            var installFfmpeg = false;

     
            if (status.YtDlpAvailable)
            {
                if (status.YtDlpNeedsUpdate)
                {
                    InstallMessage = LocalizationService.GetString("Dependencies.UpdatingYtDlp", "Actualizando yt-dlp...");
                    await Task.Delay(300);
                    installYtDlp = true;
                }
                else if (status.YtDlpIsSystem)
                {
                    InstallMessage = LocalizationService.GetString("Dependencies.UsingSystemYtDlp", "Usando yt-dlp del sistema");
                    await Task.Delay(500);
                }
            }
            else
            {
                installYtDlp = true;
            }

            if (status.FfmpegAvailable)
            {
                if (status.FfmpegIsSystem)
                {
                    InstallMessage = LocalizationService.GetString("Dependencies.UsingSystemFfmpeg", "Usando ffmpeg del sistema");
                    await Task.Delay(500);
                }
            }
            else
            {
                installFfmpeg = true;
            }

            if (!installYtDlp && !installFfmpeg)
            {
                IsInstalling = false;
                return;
            }

            var progress = new Progress<DependencyInstallProgress>(update =>
            {
                if (!string.IsNullOrEmpty(update.Message))
                    InstallMessage = update.Message;
                InstallProgress = update.ProgressPercent;
            });

            await _dependencyService.InstallMissingDependenciesAsync(installYtDlp, installFfmpeg, progress);
            IsInstalling = false;
        }
        catch (Exception ex)
        {
            InstallHasError = true;
            InstallMessage = LocalizationService.GetString("Dependencies.Error", "Error al descargar dependencias")
                + ": " + ex.Message;
        }
    }

    [RelayCommand]
    private async Task RetryInstallAsync()
    {
        InstallHasError = false;
        InstallProgress = 0;
        await InitializeAsync();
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

using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Dall.App.Services;
using Dall.App.ViewModels;
using Dall.App.Views;

namespace Dall.App;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var settingsService = new SettingsService();
            var localizationService = new LocalizationService();
            localizationService.ApplyLanguage(settingsService.Load().Language);

            var dependencyService = new DependencyService();
            var ytDlpService = new YtDlpService(dependencyService);
            var downloadVm = new DownloadViewModel(ytDlpService, settingsService, dependencyService);
            var settingsVm = new SettingsViewModel(settingsService);
            var updateService = new UpdateService();
            var updateVm = new UpdateViewModel(updateService);
            var mainVm = new MainWindowViewModel(downloadVm, settingsVm, updateVm, settingsService, localizationService, dependencyService);

            desktop.MainWindow = new MainWindow
            {
                DataContext = mainVm
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}

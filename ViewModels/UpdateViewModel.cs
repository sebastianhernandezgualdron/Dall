using System.Diagnostics;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dall.App.Services;

namespace Dall.App.ViewModels;

public partial class UpdateViewModel : ViewModelBase
{
    private readonly UpdateService _service;

    [ObservableProperty]
    private bool _updateAvailable;

    [ObservableProperty]
    private string _latestVersion = string.Empty;

    [ObservableProperty]
    private string _releaseNotesUrl = string.Empty;

    [ObservableProperty]
    private bool _isDownloading;

    [ObservableProperty]
    private double _downloadProgress;

    [ObservableProperty]
    private string? _downloadedPath;

    [ObservableProperty]
    private string? _statusMessage;

    public string CurrentVersion { get; }

    public UpdateViewModel(UpdateService service)
    {
        _service = service;
        CurrentVersion = service.CurrentVersion.ToString();
    }

    public async Task CheckOnStartupAsync()
    {
        var info = await _service.CheckForUpdateAsync();
        if (info is null) return;

        LatestVersion = info.Version;
        ReleaseNotesUrl = info.ReleasePageUrl;
        UpdateAvailable = true;
    }

    [RelayCommand]
    private async Task DownloadAsync()
    {
        if (IsDownloading) return;

        var info = new UpdateInfo(LatestVersion, string.Empty, ReleaseNotesUrl, 0);
        var check = await _service.CheckForUpdateAsync();
        if (check is null) return;
        info = check;

        try
        {
            IsDownloading = true;
            DownloadProgress = 0;
            StatusMessage = "Descargando...";

            var folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Downloads");
            var progress = new Progress<double>(pct =>
            {
                DownloadProgress = pct;
                StatusMessage = $"Descargando... {pct:0}%";
            });

            DownloadedPath = await _service.DownloadAsync(info, folder, progress);
            StatusMessage = "Descarga completa";
        }
        catch (Exception ex)
        {
            StatusMessage = "Error: " + ex.Message;
        }
        finally
        {
            IsDownloading = false;
        }
    }

    [RelayCommand]
    private void OpenDownloaded()
    {
        if (string.IsNullOrEmpty(DownloadedPath)) return;
        var folder = Path.GetDirectoryName(DownloadedPath);
        if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) return;

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"\"{folder}\"",
                UseShellExecute = true
            });
        }
        catch
        {
        }
    }

    [RelayCommand]
    private void OpenReleasePage()
    {
        if (string.IsNullOrEmpty(ReleaseNotesUrl)) return;
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = ReleaseNotesUrl,
                UseShellExecute = true
            });
        }
        catch
        {
        }
    }
}

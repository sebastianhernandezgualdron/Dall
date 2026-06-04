using System.Collections.ObjectModel;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dall.App.Models;
using Dall.App.Services;

namespace Dall.App.ViewModels;

public partial class DownloadViewModel : ViewModelBase
{
    private readonly IYtDlpService _ytDlpService;
    private readonly ISettingsService _settingsService;

    [ObservableProperty]
    private string _url = string.Empty;

    [ObservableProperty]
    private string _currentFolder = string.Empty;

    [ObservableProperty]
    private FileItemViewModel? _selectedFile;

    public ObservableCollection<FileItemViewModel> Files { get; } = [];

    [ObservableProperty]
    private DownloadItemViewModel? _activeDownload;

    [ObservableProperty]
    private bool _isGridView = true;

    [RelayCommand]
    private void ToggleView()
    {
        IsGridView = !IsGridView;
    }

    public DownloadViewModel(IYtDlpService ytDlpService, ISettingsService settingsService)
    {
        _ytDlpService = ytDlpService;
        _settingsService = settingsService;
        RefreshFiles();
    }

    [RelayCommand(CanExecute = nameof(CanStartDownload))]
    private async Task StartDownloadAsync()
    {
        if (string.IsNullOrWhiteSpace(Url)) return;

        var urlToDownload = Url.Trim();
        Url = string.Empty;

        ActiveDownload = new DownloadItemViewModel
        {
            Url = urlToDownload,
            Title = "Obteniendo información...",
            Status = DownloadStatus.Pending,
            ProgressPercent = 0
        };

        var settings = _settingsService.Load();
        var outputFolder = settings.DownloadFolder;
        Directory.CreateDirectory(outputFolder);

        var cts = new CancellationTokenSource();
        ActiveDownload.CancellationSource = cts;

        var progress = new Progress<DownloadItem>(update =>
        {
            if (ActiveDownload == null) return;
            ActiveDownload.Title = update.Title;
            ActiveDownload.FileName = update.FileName;
            ActiveDownload.ProgressPercent = update.ProgressPercent;
            ActiveDownload.Speed = update.Speed;
            ActiveDownload.Eta = update.Eta;
            ActiveDownload.Status = update.Status;
            ActiveDownload.ErrorMessage = update.ErrorMessage;
        });

        try
        {
            await _ytDlpService.DownloadAsync(urlToDownload, outputFolder, progress, cts.Token);
            ActiveDownload = null;
            RefreshFiles();
        }
        catch (OperationCanceledException)
        {
            ActiveDownload = null;
        }
        catch (Exception ex)
        {
            if (ActiveDownload != null)
            {
                ActiveDownload.Status = DownloadStatus.Failed;
                ActiveDownload.ErrorMessage = ex.Message;
            }
        }
    }

    private bool CanStartDownload() => !string.IsNullOrWhiteSpace(Url);

    partial void OnUrlChanged(string value)
    {
        StartDownloadCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private void CancelActiveDownload()
    {
        if (ActiveDownload != null && ActiveDownload.CancellationSource != null)
        {
            ActiveDownload.CancellationSource.Cancel();
            ActiveDownload = null;
        }
    }


    [RelayCommand]
    public void RefreshFiles()
    {
        var settings = _settingsService.Load();
        CurrentFolder = settings.DownloadFolder;

        Files.Clear();

        if (!Directory.Exists(CurrentFolder))
        {
            Directory.CreateDirectory(CurrentFolder);
            return;
        }

        var files = Directory.GetFiles(CurrentFolder)
            .Select(f => new FileInfo(f))
            .OrderByDescending(f => f.CreationTime);

        foreach (var file in files)
        {
            Files.Add(new FileItemViewModel
            {
                FileName = file.Name,
                FullPath = file.FullName,
                Extension = file.Extension.TrimStart('.').ToUpperInvariant(),
                SizeText = FormatFileSize(file.Length),
                DateText = file.CreationTime.ToString("dd/MM/yyyy HH:mm")
            });
        }
    }

    [RelayCommand]
    private void OpenFile()
    {
        if (SelectedFile == null) return;

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = SelectedFile.FullPath,
                UseShellExecute = true
            });
        }
        catch { }
    }

    [RelayCommand]
    private void OpenFolder()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = CurrentFolder,
                UseShellExecute = true
            });
        }
        catch { }
    }

    [RelayCommand]
    private void DeleteFile()
    {
        if (SelectedFile == null) return;

        try
        {
            File.Delete(SelectedFile.FullPath);
            Files.Remove(SelectedFile);
            SelectedFile = null;
        }
        catch { }
    }

    private static string FormatFileSize(long bytes)
    {
        return bytes switch
        {
            < 1024 => $"{bytes} B",
            < 1024 * 1024 => $"{bytes / 1024.0:F1} KB",
            < 1024 * 1024 * 1024 => $"{bytes / (1024.0 * 1024):F1} MB",
            _ => $"{bytes / (1024.0 * 1024 * 1024):F2} GB"
        };
    }
}

public partial class FileItemViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _fileName = string.Empty;

    [ObservableProperty]
    private string _fullPath = string.Empty;

    [ObservableProperty]
    private string _extension = string.Empty;

    [ObservableProperty]
    private string _sizeText = string.Empty;

    [ObservableProperty]
    private string _dateText = string.Empty;
}

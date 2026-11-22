using System.Collections.ObjectModel;
using System.Diagnostics;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dall.App.Helpers;
using Dall.App.Models;
using Dall.App.Services;

namespace Dall.App.ViewModels;

public partial class DownloadViewModel : ViewModelBase
{
    private readonly IYtDlpService _ytDlpService;
    private readonly ISettingsService _settingsService;
    private readonly IDependencyService? _deps;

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

    [ObservableProperty]
    private bool _showOptionsPanel;

    [ObservableProperty]
    private DownloadOptionsViewModel? _optionsVm;

    [ObservableProperty]
    private bool _showPlaylistPanel;

    [ObservableProperty]
    private PlaylistOptionsViewModel? _playlistOptionsVm;

    [RelayCommand]
    private void ToggleView()
    {
        IsGridView = !IsGridView;
    }

    public DownloadViewModel(IYtDlpService ytDlpService, ISettingsService settingsService, IDependencyService? deps = null)
    {
        _ytDlpService = ytDlpService;
        _settingsService = settingsService;
        _deps = deps;
        _settingsService.SettingsSaved += (_, _) => RefreshFiles();
        RefreshFiles();
    }
    [RelayCommand(CanExecute = nameof(CanStartDownload))]
    private async Task AnalyzeUrlAsync()
    {
        if (string.IsNullOrWhiteSpace(Url)) return;

        var urlToAnalyze = Url.Trim();

        ShowOptionsPanel = true;

        OptionsVm = new DownloadOptionsViewModel(
            urlToAnalyze,
            _ytDlpService,
            onConfirm: options =>
            {
                ShowOptionsPanel = false;
                OptionsVm = null;
                Url = string.Empty;
                _ = StartDownloadWithOptionsAsync(urlToAnalyze, options);
            },
            onCancel: () =>
            {
                ShowOptionsPanel = false;
                OptionsVm = null;
            },
            onPlaylistDetected: playlistInfo =>
            {
                ShowOptionsPanel = false;
                OptionsVm = null;

                ShowPlaylistPanel = true;
                PlaylistOptionsVm = new PlaylistOptionsViewModel(
                    playlistInfo,
                    onConfirm: videos =>
                    {
                        ShowPlaylistPanel = false;
                        PlaylistOptionsVm = null;
                        Url = string.Empty;
                        _ = StartPlaylistDownloadAsync(videos);
                    },
                    onCancel: () =>
                    {
                        ShowPlaylistPanel = false;
                        PlaylistOptionsVm = null;
                    });
            });
    }

    private async Task StartPlaylistDownloadAsync(List<PlaylistVideo> videos)
    {
        var settings = _settingsService.Load();
        var outputFolder = settings.DownloadFolder;
        Directory.CreateDirectory(outputFolder);

        var cts = new CancellationTokenSource();
        var total = videos.Count;

        ActiveDownload = new DownloadItemViewModel
        {
            Url = "Playlist",
            Title = LocalizationService.GetString("Download.PlaylistProgress", "Descargando playlist..."),
            Status = DownloadStatus.Downloading,
            ProgressPercent = 0,
            PlaylistPosition = 1,
            PlaylistTotal = total,
            CancellationSource = cts
        };

        var downloadedCount = 0;
        var skippedCount = 0;

        for (int i = 0; i < videos.Count; i++)
        {
            if (cts.IsCancellationRequested)
                break;

            var video = videos[i];
            var position = i + 1;

            if (ActiveDownload != null)
            {
                ActiveDownload.PlaylistPosition = position;
                ActiveDownload.Title = video.Title;
                ActiveDownload.ProgressPercent = 0;
                ActiveDownload.Status = DownloadStatus.Downloading;
                ActiveDownload.ErrorMessage = null;
            }

            var options = GetOptionsFromFormat(video.SelectedFormat);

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

            // Resetear progreso visual antes de empezar cada video
            if (ActiveDownload != null)
            {
                ActiveDownload.Title = video.Title;
                ActiveDownload.ProgressPercent = 0;
                ActiveDownload.Speed = "";
                ActiveDownload.Eta = "";
                ActiveDownload.Status = DownloadStatus.Downloading;
            }

            try
            {
                await _ytDlpService.DownloadAsync(video.Url, outputFolder, progress, cts.Token, options);
                downloadedCount++;
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                if (IsPrivateOrUnavailableError(ex.Message))
                {
                    skippedCount++;
                    continue;
                }

                if (ActiveDownload != null)
                {
                    ActiveDownload.Status = DownloadStatus.Failed;
                    ActiveDownload.ErrorMessage = $"Video {position}: {ex.Message}";
                }
            }
        }

        if (ActiveDownload != null)
        {
            if (ActiveDownload.Status != DownloadStatus.Cancelled)
            {
                ActiveDownload.Status = DownloadStatus.Completed;
                ActiveDownload.ProgressPercent = 100;

                if (skippedCount > 0)
                {
                    ActiveDownload.Title = string.Format(
                        LocalizationService.GetString("Download.PlaylistResult", "{0} descargados, {1} omitidos"),
                        downloadedCount, skippedCount);
                }
                else
                {
                    ActiveDownload.Title = LocalizationService.GetString("Download.Completed", "Completado");
                }
            }
        }

        await Task.Delay(3000);
        ActiveDownload = null;
        RefreshFiles();
    }

    private static bool IsPrivateOrUnavailableError(string errorMessage)
    {
        if (string.IsNullOrEmpty(errorMessage)) return false;

        var lower = errorMessage.ToLowerInvariant();
        return lower.Contains("private video") ||
               lower.Contains("sign in") ||
               lower.Contains("members-only") ||
               lower.Contains("members only") ||
               lower.Contains("video unavailable") ||
               lower.Contains("unavailable") ||
               lower.Contains("deleted") ||
               lower.Contains("removed") ||
               lower.Contains("not available") ||
               lower.Contains("age-restricted") ||
               lower.Contains("age restricted") ||
               lower.Contains("content warning") ||
               lower.Contains("blocked") ||
               lower.Contains("region") ||
               lower.Contains("copyright") ||
               lower.Contains("terminated");
    }

    private static DownloadOptions GetOptionsFromFormat(string format)
    {
        var best = LocalizationService.GetString("DownloadOptions.Best", "Mejor calidad");
        var p1080 = LocalizationService.GetString("DownloadOptions.1080p", "1080p");
        var p720 = LocalizationService.GetString("DownloadOptions.720p", "720p");
        var audio = LocalizationService.GetString("DownloadOptions.AudioOnly", "Solo audio (MP3)");
        var gifOrig = LocalizationService.GetString("DownloadOptions.GifOriginal", "GIF original");
        var gifMp4 = LocalizationService.GetString("DownloadOptions.GifAsMp4", "Convertir a MP4");
        var imageOrig = LocalizationService.GetString("DownloadOptions.ImageOriginal", "Original");

        var options = new DownloadOptions();

        if (format == p1080)
        {
            options.FormatSelection = "1080p";
        }
        else if (format == p720)
        {
            options.FormatSelection = "720p";
        }
        else if (format == audio)
        {
            options.FormatSelection = "audio";
            options.ExtractAudio = true;
        }
        else if (format == gifOrig)
        {
            options.FormatSelection = "gif";
        }
        else if (format == gifMp4)
        {
            options.FormatSelection = "mp4";
        }
        else if (format == imageOrig)
        {
            options.FormatSelection = "image";
        }
        else
        {
            options.FormatSelection = "best";
        }

        return options;
    }

    private async Task StartDownloadWithOptionsAsync(string url, DownloadOptions options)
    {
        var settings = _settingsService.Load();
        var outputFolder = settings.DownloadFolder;
        Directory.CreateDirectory(outputFolder);

        var cts = new CancellationTokenSource();

        ActiveDownload = new DownloadItemViewModel
        {
            Url = url,
            Title = LocalizationService.GetString("Download.Downloading", "Descargando..."),
            Status = DownloadStatus.Pending,
            ProgressPercent = 0,
            CancellationSource = cts
        };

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
            await _ytDlpService.DownloadAsync(url, outputFolder, progress, cts.Token, options);
            RefreshFiles();
            await Task.Delay(1500);
            ActiveDownload = null;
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
            LogAppError("StartDownloadWithOptionsAsync", ex);
        }
    }

    private static void LogAppError(string context, Exception ex)
    {
        try
        {
            var logDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Dall", "logs");
            Directory.CreateDirectory(logDir);
            var logFile = Path.Combine(logDir, "app.log");
            File.AppendAllText(logFile, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{context}] {ex.Message}\n{ex.StackTrace}\n\n");
        }
        catch { }
    }

    private bool CanStartDownload() => !string.IsNullOrWhiteSpace(Url);

    partial void OnUrlChanged(string value)
    {
        AnalyzeUrlCommand.NotifyCanExecuteChanged();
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
            .Where(f => !Path.GetFileName(f).StartsWith('.'))
            .Select(f => new FileInfo(f))
            .OrderByDescending(f => f.CreationTime)
            .ToList();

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

        _ = LoadThumbnailsAsync(files);
    }

    private async Task LoadThumbnailsAsync(List<FileInfo> files)
    {
        var cacheDir = Path.Combine(CurrentFolder, ".thumbnails");
        try
        {
            if (!Directory.Exists(cacheDir))
            {
                var dirInfo = Directory.CreateDirectory(cacheDir);
                dirInfo.Attributes |= FileAttributes.Hidden;
            }
        }
        catch { }

        string ffmpeg = "";
        try { ffmpeg = _deps?.GetFfmpegPath() ?? ""; } catch { }

        foreach (var file in files)
        {
            var item = Files.FirstOrDefault(f => f.FullPath == file.FullName);
            if (item == null) continue;

            var ext = file.Extension.ToLowerInvariant();

            if (ext is ".jpg" or ".jpeg" or ".png" or ".webp" or ".bmp")
            {
                try
                {
                    using var stream = File.OpenRead(file.FullName);
                    item.Thumbnail = Bitmap.DecodeToWidth(stream, 300);
                }
                catch { }
            }
            else if (ext is ".mp4" or ".mkv" or ".webm" or ".avi" or ".mov" or ".flv" or ".mp3" or ".m4a" or ".flac")
            {
                var thumbFileName = Path.GetFileNameWithoutExtension(file.Name) + "_" + file.Length + ".jpg";
                var cachePath = Path.Combine(cacheDir, thumbFileName);

                if (File.Exists(cachePath))
                {
                    try
                    {
                        using var stream = File.OpenRead(cachePath);
                        item.Thumbnail = Bitmap.DecodeToWidth(stream, 300);
                        continue;
                    }
                    catch { }
                }

                if (!string.IsNullOrEmpty(ffmpeg) && File.Exists(ffmpeg))
                {
                    try
                    {
                        var args = ext is ".mp3" or ".m4a" or ".flac"
                            ? $"-i \"{file.FullName}\" -an -vcodec copy \"{cachePath}\" -y"
                            : $"-ss 00:00:01 -i \"{file.FullName}\" -vframes 1 -s 320x180 \"{cachePath}\" -y";

                        var res = await ProcessRunner.RunAsync(ffmpeg, args);
                        if (res.Success && File.Exists(cachePath))
                        {
                            using var stream = File.OpenRead(cachePath);
                            item.Thumbnail = Bitmap.DecodeToWidth(stream, 300);
                        }
                    }
                    catch { }
                }
            }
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

    [ObservableProperty]
    private Bitmap? _thumbnail;
}

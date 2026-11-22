using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dall.App.Models;
using Dall.App.Services;

namespace Dall.App.ViewModels;

public partial class DownloadOptionsViewModel : ViewModelBase
{
    private readonly string _url;
    private readonly IYtDlpService _ytDlpService;
    private readonly Action<DownloadOptions> _onConfirm;
    private readonly Action _onCancel;
    private readonly Action<PlaylistInfo>? _onPlaylistDetected;

    [ObservableProperty]
    private MediaInfo _mediaInfo = new();

    [ObservableProperty]
    private Bitmap? _thumbnail;

    [ObservableProperty]
    private string _selectedFormat = string.Empty;

    public string SummaryText => IsTimeRangeEnabled && CanShowTimeRange
        ? $"{SelectedFormat} • {SelectedDurationText}"
        : SelectedFormat;

    [ObservableProperty]
    private ObservableCollection<string> _formats = new();

    [ObservableProperty]
    private bool _isLoading = true;

    [ObservableProperty]
    private string _loadingText = string.Empty;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private bool _canShowTimeRange;

    [ObservableProperty]
    private bool _isTimeRangeEnabled;

    [ObservableProperty]
    private double _totalDurationSeconds = 100;

    [ObservableProperty]
    private double _startSeconds;

    [ObservableProperty]
    private double _endSeconds = 100;

    [ObservableProperty]
    private string _startTimeText = "00:00";

    [ObservableProperty]
    private string _endTimeText = "00:00";

    [ObservableProperty]
    private string _selectedDurationText = "00:00";

    [ObservableProperty]
    private string _totalDurationText = "00:00";

    public DownloadOptionsViewModel(
        string url,
        IYtDlpService ytDlpService,
        Action<DownloadOptions> onConfirm,
        Action onCancel,
        Action<PlaylistInfo>? onPlaylistDetected = null)
    {
        _url = url;
        _ytDlpService = ytDlpService;
        _onConfirm = onConfirm;
        _onCancel = onCancel;
        _onPlaylistDetected = onPlaylistDetected;

        LoadingText = LocalizationService.GetString("DownloadOptions.Loading", "Obteniendo información...");
        _ = LoadMediaInfoAsync();
    }

    private async Task LoadMediaInfoAsync()
    {
        try
        {
            MediaInfo = await _ytDlpService.GetMediaInfoAsync(_url);

            if (MediaInfo.IsPlaylist)
            {
                var playlistInfo = await _ytDlpService.GetPlaylistInfoAsync(_url);

                if (playlistInfo.Videos.Count > 0 && _onPlaylistDetected != null)
                {
                    _onPlaylistDetected(playlistInfo);
                    return;
                }
            }

            if (!string.IsNullOrEmpty(MediaInfo.ThumbnailUrl))
            {
                try
                {
                    using var client = new HttpClient();
                    var bytes = await client.GetByteArrayAsync(MediaInfo.ThumbnailUrl);
                    using var stream = new MemoryStream(bytes);
                    Thumbnail = new Bitmap(stream);
                }
                catch {  }
            }


            Formats.Clear();
            switch (MediaInfo.Kind)
            {
                case MediaKind.Video:
                case MediaKind.Playlist:
                    Formats.Add(LocalizationService.GetString("DownloadOptions.Best", "Mejor calidad"));
                    Formats.Add(LocalizationService.GetString("DownloadOptions.1080p", "1080p"));
                    Formats.Add(LocalizationService.GetString("DownloadOptions.720p", "720p"));
                    Formats.Add(LocalizationService.GetString("DownloadOptions.AudioOnly", "Solo audio (MP3)"));
                    break;

                case MediaKind.AudioOnly:
                    Formats.Add(LocalizationService.GetString("DownloadOptions.AudioOnly", "Solo audio (MP3)"));
                    break;

                case MediaKind.Gif:
                    Formats.Add(LocalizationService.GetString("DownloadOptions.GifOriginal", "GIF original"));
                    Formats.Add(LocalizationService.GetString("DownloadOptions.GifAsMp4", "Convertir a MP4"));
                    break;

                case MediaKind.Image:
                    Formats.Add(LocalizationService.GetString("DownloadOptions.ImageOriginal", "Original"));
                    break;
            }

            if (Formats.Count > 0)
                SelectedFormat = Formats[0];

            if (MediaInfo.Duration.HasValue && MediaInfo.Duration.Value.TotalSeconds > 1 &&
                (MediaInfo.Kind == MediaKind.Video || MediaInfo.Kind == MediaKind.AudioOnly))
            {
                CanShowTimeRange = true;
                TotalDurationSeconds = MediaInfo.Duration.Value.TotalSeconds;
                TotalDurationText = FormatTime(MediaInfo.Duration.Value);
                StartSeconds = 0;
                EndSeconds = TotalDurationSeconds;
                UpdateRangeTexts();
            }

            IsLoading = false;
        }
        catch (Exception ex)
        {
            IsLoading = false;
            ErrorMessage = LocalizationService.GetString("DownloadOptions.Error", "Error al obtener información")
                + ": " + ex.Message;
        }
    }

    [RelayCommand]
    private void Confirm()
    {
        var options = GetSelectedOptions();
        if (options != null)
        {
            _onConfirm(options);
        }
    }

    [RelayCommand]
    private void Cancel()
    {
        _onCancel();
    }

    partial void OnStartSecondsChanged(double value) => UpdateRangeTexts();
    partial void OnEndSecondsChanged(double value) => UpdateRangeTexts();
    partial void OnSelectedFormatChanged(string value) => OnPropertyChanged(nameof(SummaryText));
    partial void OnIsTimeRangeEnabledChanged(bool value) => OnPropertyChanged(nameof(SummaryText));

    private void UpdateRangeTexts()
    {
        var startTs = TimeSpan.FromSeconds(Math.Max(0, StartSeconds));
        var endTs = TimeSpan.FromSeconds(Math.Min(TotalDurationSeconds, Math.Max(StartSeconds, EndSeconds)));
        var diffTs = endTs - startTs;

        StartTimeText = FormatTime(startTs);
        EndTimeText = FormatTime(endTs);

        var formatStr = LocalizationService.GetString("DownloadOptions.SelectedClip", "{0} seleccionados");
        SelectedDurationText = string.Format(formatStr, FormatTime(diffTs));
        OnPropertyChanged(nameof(SummaryText));
    }

    private string FormatTime(TimeSpan ts)
    {
        return TotalDurationSeconds >= 3600
            ? $"{(int)ts.TotalHours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}"
            : $"{ts.Minutes:D2}:{ts.Seconds:D2}";
    }

    [RelayCommand]
    private void DecrementStart()
    {
        StartSeconds = Math.Max(0, StartSeconds - 1);
    }

    [RelayCommand]
    private void IncrementStart()
    {
        StartSeconds = Math.Min(EndSeconds - 1, StartSeconds + 1);
    }

    [RelayCommand]
    private void DecrementEnd()
    {
        EndSeconds = Math.Max(StartSeconds + 1, EndSeconds - 1);
    }

    [RelayCommand]
    private void IncrementEnd()
    {
        EndSeconds = Math.Min(TotalDurationSeconds, EndSeconds + 1);
    }

    private DownloadOptions? GetSelectedOptions()
    {
        if (string.IsNullOrEmpty(SelectedFormat)) return null;

        var options = new DownloadOptions();

        var best = LocalizationService.GetString("DownloadOptions.Best", "Mejor calidad");
        var p1080 = LocalizationService.GetString("DownloadOptions.1080p", "1080p");
        var p720 = LocalizationService.GetString("DownloadOptions.720p", "720p");
        var audio = LocalizationService.GetString("DownloadOptions.AudioOnly", "Solo audio (MP3)");
        var gifOrig = LocalizationService.GetString("DownloadOptions.GifOriginal", "GIF original");
        var gifMp4 = LocalizationService.GetString("DownloadOptions.GifAsMp4", "Convertir a MP4");
        var imageOrig = LocalizationService.GetString("DownloadOptions.ImageOriginal", "Original");

        if (SelectedFormat == best)
        {
            options.FormatSelection = "best";
        }
        else if (SelectedFormat == p1080)
        {
            options.FormatSelection = "1080p";
        }
        else if (SelectedFormat == p720)
        {
            options.FormatSelection = "720p";
        }
        else if (SelectedFormat == audio)
        {
            options.FormatSelection = "audio";
            options.ExtractAudio = true;
        }
        else if (SelectedFormat == gifOrig)
        {
            options.FormatSelection = "gif";
        }
        else if (SelectedFormat == gifMp4)
        {
            options.FormatSelection = "mp4";
        }
        else if (SelectedFormat == imageOrig)
        {
            options.FormatSelection = "image";
        }

        if (IsTimeRangeEnabled && CanShowTimeRange && EndSeconds > StartSeconds)
        {
            options.EnableTimeRange = true;
            options.StartTime = TimeSpan.FromSeconds(StartSeconds);
            options.EndTime = TimeSpan.FromSeconds(EndSeconds);
        }

        return options;
    }
}

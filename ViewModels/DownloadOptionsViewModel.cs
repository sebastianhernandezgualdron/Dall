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

    [ObservableProperty]
    private ObservableCollection<string> _formats = new();

    [ObservableProperty]
    private bool _isLoading = true;

    [ObservableProperty]
    private string _loadingText = string.Empty;

    [ObservableProperty]
    private string? _errorMessage;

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

        return options;
    }
}

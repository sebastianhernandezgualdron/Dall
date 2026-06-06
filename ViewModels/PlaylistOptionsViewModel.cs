using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dall.App.Models;
using Dall.App.Services;

namespace Dall.App.ViewModels;

public partial class PlaylistOptionsViewModel : ViewModelBase
{
    private readonly Action<List<PlaylistVideo>> _onConfirm;
    private readonly Action _onCancel;

    [ObservableProperty]
    private string _playlistTitle = string.Empty;

    [ObservableProperty]
    private int _videoCount;

    [ObservableProperty]
    private ObservableCollection<PlaylistVideoItemViewModel> _videos = new();

    [ObservableProperty]
    private bool _isLoading = true;

    [ObservableProperty]
    private string _loadingText = string.Empty;

    [ObservableProperty]
    private string? _errorMessage;

    public PlaylistOptionsViewModel(
        PlaylistInfo playlistInfo,
        Action<List<PlaylistVideo>> onConfirm,
        Action onCancel)
    {
        _onConfirm = onConfirm;
        _onCancel = onCancel;

        PlaylistTitle = playlistInfo.Title;
        VideoCount = playlistInfo.Count;

        LoadingText = LocalizationService.GetString("PlaylistOptions.Loading", "Cargando playlist...");

        foreach (var video in playlistInfo.Videos)
        {
            var item = new PlaylistVideoItemViewModel
            {
                Title = video.Title,
                Url = video.Url,
                DurationText = video.DurationText,
                SelectedFormat = LocalizationService.GetString("DownloadOptions.Best", "Mejor calidad")
            };

            item.AvailableFormats =
            [
                LocalizationService.GetString("DownloadOptions.Best", "Mejor calidad"),
                LocalizationService.GetString("DownloadOptions.1080p", "1080p"),
                LocalizationService.GetString("DownloadOptions.720p", "720p"),
                LocalizationService.GetString("DownloadOptions.AudioOnly", "Solo audio (MP3)")
            ];
            item.SelectedFormat = item.AvailableFormats[0];

            Videos.Add(item);
        }

        IsLoading = false;
    }

    [RelayCommand]
    private void Confirm()
    {
        var result = new List<PlaylistVideo>();
        foreach (var vm in Videos)
        {
            if (!vm.IsAvailable) continue;

            result.Add(new PlaylistVideo
            {
                Title = vm.Title,
                Url = vm.Url,
                SelectedFormat = vm.SelectedFormat
            });
        }

        _onConfirm(result);
    }

    [RelayCommand]
    private void Cancel()
    {
        _onCancel();
    }

    public string DownloadButtonText =>
        string.Format(LocalizationService.GetString("PlaylistOptions.DownloadAll", "Descargar {0} videos"), VideoCount);
}

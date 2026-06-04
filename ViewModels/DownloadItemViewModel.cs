using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dall.App.Models;
using Dall.App.Services;

namespace Dall.App.ViewModels;


public partial class DownloadItemViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _url = string.Empty;

    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private string _fileName = string.Empty;

    [ObservableProperty]
    private double _progressPercent;

    [ObservableProperty]
    private string _speed = string.Empty;

    [ObservableProperty]
    private string _eta = string.Empty;

    [ObservableProperty]
    private DownloadStatus _status = DownloadStatus.Pending;

    [ObservableProperty]
    private string? _errorMessage;

    public CancellationTokenSource? CancellationSource { get; set; }

    public string StatusText => Status switch
    {
        DownloadStatus.Pending => LocalizationService.GetString("Download.Pending", "En espera"),
        DownloadStatus.Downloading => $"{ProgressPercent:F1}% - {Speed} - ETA {Eta}",
        DownloadStatus.Converting => LocalizationService.GetString("Download.Converting", "Convirtiendo..."),
        DownloadStatus.Completed => LocalizationService.GetString("Download.Completed", "Completado"),
        DownloadStatus.Failed => $"{LocalizationService.GetString("Download.ErrorPrefix", "Error")}: {ErrorMessage}",
        DownloadStatus.Cancelled => LocalizationService.GetString("Download.Cancelled", "Cancelado"),
        _ => ""
    };

    partial void OnProgressPercentChanged(double value) => OnPropertyChanged(nameof(StatusText));
    partial void OnSpeedChanged(string value) => OnPropertyChanged(nameof(StatusText));
    partial void OnEtaChanged(string value) => OnPropertyChanged(nameof(StatusText));
    partial void OnStatusChanged(DownloadStatus value) => OnPropertyChanged(nameof(StatusText));
    partial void OnErrorMessageChanged(string? value) => OnPropertyChanged(nameof(StatusText));

    [RelayCommand]
    private void Cancel()
    {
        CancellationSource?.Cancel();
    }
}

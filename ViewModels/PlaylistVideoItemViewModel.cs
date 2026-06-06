using CommunityToolkit.Mvvm.ComponentModel;
using Dall.App.Models;

namespace Dall.App.ViewModels;

public partial class PlaylistVideoItemViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private string _url = string.Empty;

    [ObservableProperty]
    private string _durationText = string.Empty;

    [ObservableProperty]
    private string _selectedFormat = string.Empty;

    [ObservableProperty]
    private bool _isAvailable = true;

    [ObservableProperty]
    private string[] _availableFormats = [];
}

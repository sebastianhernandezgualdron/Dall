using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Dall.App.ViewModels;

namespace Dall.App.Views;

public partial class SettingsView : UserControl
{
    public SettingsView()
    {
        InitializeComponent();
    }

    private async void OnSelectFolderClick(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel != null && DataContext is SettingsViewModel viewModel)
        {
            var result = await topLevel.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
            {
                Title = "Select download folder",
                AllowMultiple = false
            });

            if (result != null && result.Count > 0)
            {
                viewModel.DownloadFolder = result[0].Path.LocalPath;
            }
        }
    }
}

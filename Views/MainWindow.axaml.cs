using Avalonia.Controls;
using Dall.App.ViewModels;

namespace Dall.App.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel vm)
        {
            try
            {
                await vm.UpdateVm.CheckOnStartupAsync();
            }
            catch
            {
            }
        }
    }
}

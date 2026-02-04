using Avalonia.Controls;
using Avalonia.Interactivity;
using Comparo.UI.Avalonia.ViewModels;

namespace Comparo.UI.Avalonia;

public partial class SettingsDialog : Window
{
    public SettingsViewModel ViewModel { get; }

    public SettingsDialog()
    {
        ViewModel = new SettingsViewModel();
        DataContext = ViewModel;
        InitializeComponent();
    }

    private void OnOkClick(object? sender, RoutedEventArgs e)
    {
        Close(true);
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e)
    {
        Close(false);
    }
}

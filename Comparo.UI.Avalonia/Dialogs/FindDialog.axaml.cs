using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Comparo.UI.Avalonia.Dialogs;

public partial class FindDialog : Window
{
    public string? Query { get; private set; }

    public FindDialog()
    {
        InitializeComponent();
    }

    private void OnFindNext(object? sender, RoutedEventArgs e)
    {
        Query = FindBox.Text;
        Close(true);
    }
}

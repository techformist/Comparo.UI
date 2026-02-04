using Avalonia.Controls;
using Avalonia.Interactivity;
using System;

namespace Comparo.UI.Avalonia.Dialogs;

public partial class GoToLineDialog : Window
{
    public int? LineNumber { get; private set; }

    public GoToLineDialog()
    {
        InitializeComponent();
    }

    private void OnOk(object? sender, RoutedEventArgs e)
    {
        if (int.TryParse(LineBox.Text, out var line) && line > 0)
        {
            LineNumber = line;
            Close(true);
        }
        else
        {
            LineNumber = null;
            Close(false);
        }
    }
}

using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Comparo.UI.Avalonia.ViewModels;
using Comparo.UI.Avalonia.Dialogs;

namespace Comparo.UI.Avalonia;

public partial class MainWindow : Window
{
    private MainViewModel _vm => (MainViewModel)DataContext!;
    public MainWindow()
    {
        try
        {
            InitializeComponent();
            DataContext = new MainViewModel(this);
            _vm.RequestFind += OnRequestFind;
            _vm.RequestGoToLine += OnRequestGoToLine;
            if (FindControl<Comparo.UI.Common.Controls.OverviewMap>(this) is { } map)
            {
                map.RegionClicked += OnOverviewRegionClicked;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"MainWindow initialization error: {ex}");
            Console.WriteLine(ex.StackTrace);
            throw;
        }
    }

    private void OnOverviewRegionClicked(object? sender, int line)
    {
        ScrollToLine(line);
    }

    private async void OnRequestFind(object? sender, EventArgs e)
    {
        try
        {
            var dlg = new FindDialog();
            var result = await dlg.ShowDialog<bool?>(this);
            if (result == true && !string.IsNullOrWhiteSpace(dlg.Query))
            {
                var idx = FindLineIndex(dlg.Query!);
                if (idx >= 0) ScrollToLine(idx);
            }
        }
        catch (Exception ex)
        {
            await ShowErrorAsync("Find Error", $"An error occurred during find: {ex.Message}");
        }
    }

    private async void OnRequestGoToLine(object? sender, EventArgs e)
    {
        try
        {
            var dlg = new GoToLineDialog();
            var result = await dlg.ShowDialog<bool?>(this);
            if (result == true && dlg.LineNumber.HasValue)
            {
                ScrollToLine(dlg.LineNumber.Value - 1);
            }
        }
        catch (Exception ex)
        {
            await ShowErrorAsync("Go To Line Error", $"An error occurred: {ex.Message}");
        }
    }

    private async Task ShowErrorAsync(string title, string message)
    {
        var msgBox = new Window
        {
            Title = title,
            Width = 400,
            Height = 150,
            Content = new StackPanel
            {
                Margin = new Thickness(20),
                Children =
                {
                    new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
                    new Button
                    {
                        Content = "OK",
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(0, 20, 0, 0)
                    }
                }
            }
        };

        if (msgBox.Content is StackPanel panel && panel.Children[1] is Button btn)
        {
            btn.Click += (_, _) => msgBox.Close();
        }

        await msgBox.ShowDialog(this);
    }

    private int FindLineIndex(string query)
    {
        var lines = _vm.RightLines ?? Array.Empty<string>();
        for (int i = 0; i < lines.Length; i++)
        {
            if (lines[i].Contains(query, StringComparison.OrdinalIgnoreCase))
                return i;
        }
        return -1;
    }

    private void ScrollToLine(int lineIndex)
    {
        if (SyncView == null || lineIndex < 0) return;
        var total = Math.Max(_vm.RightLines?.Length ?? 0, _vm.LeftLines?.Length ?? 0);
        if (total == 0) return;
        var percent = Math.Clamp((double)lineIndex / Math.Max(1, total - 1), 0, 1);
        SyncView.ScrollPercent = percent;
    }

    private static T? FindControl<T>(Control root) where T : Control
    {
        if (root is T t) return t;
        if (root is ContentControl cc && cc.Content is Control childContent)
        {
            var found = FindControl<T>(childContent);
            if (found != null) return found;
        }
        if (root is Panel panel)
        {
            foreach (var c in panel.Children)
            {
                if (c is Control child)
                {
                    var found = FindControl<T>(child);
                    if (found != null) return found;
                }
            }
        }
        return null;
    }
}

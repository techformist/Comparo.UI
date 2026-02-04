using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Serilog;

namespace Comparo.UI.Avalonia;

public partial class App : Application
{
    public static MainWindow? MainWindow { get; private set; }

    public override void Initialize()
    {
        try
        {
            AvaloniaXamlLoader.Load(this);
            Log.Information("XAML loaded successfully");
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Failed to load XAML");
            throw;
        }
    }

    public override void OnFrameworkInitializationCompleted()
    {
        try
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                // Wire up global exception handlers
                desktop.ShutdownRequested += OnShutdownRequested;

                // Handle unobserved task exceptions
                TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

                desktop.MainWindow = new MainWindow();
                MainWindow = desktop.MainWindow as MainWindow;

                Log.Information("Application framework initialized");
            }
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Framework initialization failed");
            throw;
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void OnShutdownRequested(object? sender, ShutdownRequestedEventArgs e)
    {
        Log.Information("Application shutdown requested");
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        Log.Error(e.Exception, "Unobserved task exception occurred");
        e.SetObserved(); // Prevent app crash

        // Optionally show error to user
        if (MainWindow != null)
        {
            // Show error dialog on UI thread
            global::Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(async () =>
            {
                var dialog = new Window
                {
                    Title = "Unexpected Error",
                    Width = 500,
                    Height = 300,
                    Content = new TextBlock
                    {
                        Text = $"An unexpected error occurred:\\n\\n{e.Exception.InnerException?.Message ?? e.Exception.Message}\\n\\nThe application will continue running, but some operations may have failed.\\nCheck the logs for more details.",
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(20)
                    }
                };
                await dialog.ShowDialog(MainWindow);
            });
        }
    }
}

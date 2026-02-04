using Avalonia;
using Serilog;
using System;
using System.IO;
using System.Reflection;

namespace Comparo.UI.Avalonia;

class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        ConfigureLogging();

        try
        {
            Log.Information("Application starting");

            BuildAvaloniaApp()
                .StartWithClassicDesktopLifetime(args);

            Log.Information("Application shutting down gracefully");
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Application terminated unexpectedly");

            // Show error dialog for fatal errors
            try
            {
                var errorMessage = $"A fatal error occurred:\\n\\n{ex.Message}\\n\\nCheck logs folder for details.";
                Console.Error.WriteLine(errorMessage);
                Console.Error.WriteLine(ex.StackTrace);
            }
            catch
            {
                // If we can't even show the error, at least log to console
                Console.Error.WriteLine(ex.ToString());
            }

            Environment.ExitCode = 1;
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();

    private static void ConfigureLogging()
    {
        // Get executable directory for logs
        var exePath = Assembly.GetExecutingAssembly().Location;
        var exeDir = Path.GetDirectoryName(exePath) ?? Environment.CurrentDirectory;
        var logsDir = Path.Combine(exeDir, "logs");

        try
        {
            Directory.CreateDirectory(logsDir);
        }
        catch
        {
            // Fallback to temp directory if we can't create logs folder
            logsDir = Path.Combine(Path.GetTempPath(), "Comparo", "logs");
            Directory.CreateDirectory(logsDir);
        }

        var logFile = Path.Combine(logsDir, "comparo-.log");

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.Console()
            .WriteTo.File(
                logFile,
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 7,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
            .CreateLogger();

        Log.Information("Logging configured. Logs directory: {LogsDirectory}", logsDir);
    }
}

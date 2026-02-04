using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Comparo.Core.DiffAlgorithms;
using Comparo.Core.DiffModels;
using Comparo.UI.Common.Controls;
using Serilog;

namespace Comparo.UI.Avalonia.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
    private const long MaxFileSize = 200 * 1024 * 1024; // 200 MB
    private const long LargeFileSizeThreshold = 50 * 1024 * 1024; // 50 MB - show progress

    private readonly Window _window;
    private readonly DiffNavigator _navigator;
    private CancellationTokenSource? _diffCancellationTokenSource;
    private string _leftFilePath = string.Empty;
    private string _rightFilePath = string.Empty;
    private string _leftFileContent = string.Empty;
    private string _rightFileContent = string.Empty;
    private string[] _leftLines = Array.Empty<string>();
    private string[] _rightLines = Array.Empty<string>();
    private bool _isLeftFileLoaded;
    private bool _isRightFileLoaded;
    private bool _isComparing;
    private string _statusMessage = string.Empty;
    private double _progressValue;
    private SideBySideModel? _currentDiff;

    public MainViewModel(Window window)
    {
        _window = window;
        _navigator = new DiffNavigator();
        _navigator.CurrentIndexChanged += OnCurrentIndexChanged;
        _navigator.CountChanged += OnCountChanged;
    }

    public string LeftFilePath
    {
        get => _leftFilePath;
        set { _leftFilePath = value; OnPropertyChanged(); }
    }

    public string RightFilePath
    {
        get => _rightFilePath;
        set { _rightFilePath = value; OnPropertyChanged(); }
    }

    public string LeftFileContent
    {
        get => _leftFileContent;
        set { _leftFileContent = value; OnPropertyChanged(); }
    }

    public string RightFileContent
    {
        get => _rightFileContent;
        set { _rightFileContent = value; OnPropertyChanged(); }
    }

    public string[] LeftLines
    {
        get => _leftLines;
        private set { _leftLines = value; OnPropertyChanged(); }
    }

    public string[] RightLines
    {
        get => _rightLines;
        private set { _rightLines = value; OnPropertyChanged(); }
    }

    public string LeftFileExtension => Path.GetExtension(LeftFilePath ?? string.Empty).ToLowerInvariant();
    public string RightFileExtension => Path.GetExtension(RightFilePath ?? string.Empty).ToLowerInvariant();

    public bool IsLeftFileLoaded
    {
        get => _isLeftFileLoaded;
        set { _isLeftFileLoaded = value; OnPropertyChanged(); }
    }

    public bool IsRightFileLoaded
    {
        get => _isRightFileLoaded;
        set { _isRightFileLoaded = value; OnPropertyChanged(); }
    }

    public bool IsComparing
    {
        get => _isComparing;
        private set { _isComparing = value; OnPropertyChanged(); OnPropertyChanged(nameof(CanCompare)); }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set { _statusMessage = value; OnPropertyChanged(); }
    }

    public double ProgressValue
    {
        get => _progressValue;
        private set { _progressValue = value; OnPropertyChanged(); }
    }

    public bool CanCompare => IsLeftFileLoaded && IsRightFileLoaded && !IsComparing;

    public string DiffStatus => $"Diff {_navigator.CurrentIndex + 1} of {_navigator.TotalCount}";
    public SideBySideModel? CurrentDiff
    {
        get => _currentDiff;
        private set { _currentDiff = value; OnPropertyChanged(); }
    }

    public ICommand OpenLeftFileCommand => new AsyncCommand(async () => await OpenFileAsync(true));
    public ICommand OpenRightFileCommand => new AsyncCommand(async () => await OpenFileAsync(false));
    public ICommand CompareFilesCommand => new AsyncCommand(CompareFilesAsync);
    public ICommand NextDiffCommand => new RelayCommand(_ => _navigator.NavigateNext());
    public ICommand PreviousDiffCommand => new RelayCommand(_ => _navigator.NavigatePrevious());
    public ICommand OpenSettingsCommand => new RelayCommand(_ => OpenSettingsDialog());
    public ICommand GoToLineCommand => new RelayCommand(_ => RequestGoToLine?.Invoke(this, EventArgs.Empty));
    public ICommand FindCommand => new RelayCommand(_ => RequestFind?.Invoke(this, EventArgs.Empty));
    public ICommand ExportDiffCommand => new AsyncCommand(ExportDiffAsync);

    public event EventHandler? RequestFind;
    public event EventHandler? RequestGoToLine;

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private async Task OpenFileAsync(bool isLeftFile)
    {
        var storageProvider = _window.StorageProvider;
        var files = await storageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = isLeftFile ? "Open Original File" : "Open Modified File",
            AllowMultiple = false
        });

        if (files.Count > 0)
        {
            var filePath = files[0].Path.LocalPath;

            // Validate file path for security (prevent directory traversal)
            if (!ValidateFilePath(filePath))
            {
                Log.Warning("Invalid file path rejected: {FilePath}", SanitizeForLog(filePath));
                StatusMessage = "Invalid file path. Please select a valid file.";
                return;
            }

            try
            {
                var fileInfo = new FileInfo(filePath);
                Log.Information("Loading file: {FileName}, Size: {FileSize} bytes", fileInfo.Name, fileInfo.Length);

                // Check file size limit
                if (fileInfo.Length > MaxFileSize)
                {
                    StatusMessage = $"File too large ({fileInfo.Length / (1024.0 * 1024):F1} MB). Maximum size is {MaxFileSize / (1024.0 * 1024)} MB.";
                    return;
                }

                StatusMessage = isLeftFile ? "Loading left file..." : "Loading right file...";

                // Detect encoding with BOM/fallback
                var encoding = DetectEncoding(filePath);
                var content = await File.ReadAllTextAsync(filePath, encoding);

                // Split lines preserving CRLF information
                var lines = content.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);

                if (isLeftFile)
                {
                    LeftFilePath = filePath;
                    LeftFileContent = content;
                    LeftLines = lines;
                    IsLeftFileLoaded = true;
                    StatusMessage = $"Loaded left file ({lines.Length:N0} lines)";
                    Log.Information("Left file loaded successfully: {LineCount} lines", lines.Length);
                }
                else
                {
                    RightFilePath = filePath;
                    RightFileContent = content;
                    RightLines = lines;
                    IsRightFileLoaded = true;
                    StatusMessage = $"Loaded right file ({lines.Length:N0} lines)";
                    Log.Information("Right file loaded successfully: {LineCount} lines", lines.Length);
                }

                // Auto-compare once both sides are loaded
                if (IsLeftFileLoaded && IsRightFileLoaded && !IsComparing)
                {
                    await CompareFilesAsync();
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                Log.Warning(ex, "Access denied loading file: {FileName}", Path.GetFileName(filePath));
                StatusMessage = "Access denied. Please check file permissions.";
            }
            catch (IOException ex)
            {
                Log.Error(ex, "IO error loading file: {FileName}", Path.GetFileName(filePath));
                StatusMessage = $"Error loading file: {ex.Message}";
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Unexpected error loading file: {FileName}", Path.GetFileName(filePath));
                StatusMessage = $"Unexpected error: {ex.Message}";
            }
        }
    }

    private async Task CompareFilesAsync()
    {
        if (!CanCompare)
            return;

        // Cancel any ongoing diff computation
        _diffCancellationTokenSource?.Cancel();
        _diffCancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = _diffCancellationTokenSource.Token;

        IsComparing = true;
        StatusMessage = "Comparing files...";
        ProgressValue = 0;
        Log.Information("Starting file comparison");

        try
        {
            var leftLines = LeftFileContent.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
            var rightLines = RightFileContent.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);

            Log.Debug("Comparing {LeftLineCount} lines vs {RightLineCount} lines", leftLines.Length, rightLines.Length);

            // Run diff computation on background thread
            var diff = await Task.Run(() =>
            {
                var algorithm = new MyersDiff();
                return algorithm.ComputeSideBySideDiff(leftLines, rightLines);
            }, cancellationToken);

            if (cancellationToken.IsCancellationRequested)
                return;

            CurrentDiff = diff;
            _navigator.SetModel(diff);
            UpdateContentWithDiff(diff);

            StatusMessage = $"Comparison complete. Found {_navigator.TotalCount} differences.";
            ProgressValue = 100;
            Log.Information("File comparison completed. Differences found: {DiffCount}", _navigator.TotalCount);
        }
        catch (OperationCanceledException)
        {
            Log.Information("File comparison cancelled by user");
            StatusMessage = "Comparison cancelled.";
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error during file comparison");
            StatusMessage = $"Error comparing files: {ex.Message}";
        }
        finally
        {
            IsComparing = false;
        }
    }

    private void UpdateContentWithDiff(SideBySideModel diff)
    {
        var leftBuilder = new System.Text.StringBuilder();
        var rightBuilder = new System.Text.StringBuilder();

        foreach (var line in diff.Lines)
        {
            leftBuilder.AppendLine(line.LeftContent);
            rightBuilder.AppendLine(line.RightContent);
        }

        LeftFileContent = leftBuilder.ToString();
        RightFileContent = rightBuilder.ToString();
        LeftLines = LeftFileContent.Split('\n');
        RightLines = RightFileContent.Split('\n');
        OnPropertyChanged(nameof(LeftFileExtension));
        OnPropertyChanged(nameof(RightFileExtension));
    }

    private void OnCurrentIndexChanged(object? sender, int index)
    {
        OnPropertyChanged(nameof(DiffStatus));
    }

    private void OnCountChanged(object? sender, int count)
    {
        OnPropertyChanged(nameof(DiffStatus));
    }

    private void OpenSettingsDialog()
    {
        var settingsDialog = new SettingsDialog { DataContext = new SettingsViewModel() };
        settingsDialog.ShowDialog(_window);
    }

    private async Task ExportDiffAsync()
    {
        if (CurrentDiff == null)
            return;

        var storageProvider = _window.StorageProvider;
        var file = await storageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Export Diff",
            SuggestedFileName = "diff.patch",
            ShowOverwritePrompt = true
        });

        if (file == null)
            return;

        var diffText = BuildUnifiedDiff(CurrentDiff);
        await File.WriteAllTextAsync(file.Path.LocalPath, diffText);
    }

    private string BuildUnifiedDiff(SideBySideModel diff)
    {
        var sb = new StringBuilder();

        // Standard unified diff headers
        sb.AppendLine($"--- {Path.GetFileName(LeftFilePath) ?? "a"}");
        sb.AppendLine($"+++ {Path.GetFileName(RightFilePath) ?? "b"}");

        // Build hunks
        var hunks = new List<(int leftStart, int leftCount, int rightStart, int rightCount, List<string> lines)>();
        var currentHunk = (leftStart: 1, leftCount: 0, rightStart: 1, rightCount: 0, lines: new List<string>());
        int leftLine = 1, rightLine = 1;
        int unchangedCount = 0;
        const int contextLines = 3;

        foreach (var line in diff.Lines)
        {
            var changeType = line.ChangeType;

            if (changeType == ChangeType.Unchanged)
            {
                unchangedCount++;
                if (unchangedCount <= contextLines * 2)
                {
                    // Include context lines
                    currentHunk.lines.Add($" {line.LeftContent ?? string.Empty}");
                    currentHunk.leftCount++;
                    currentHunk.rightCount++;
                }
                else if (unchangedCount == contextLines * 2 + 1)
                {
                    // Start new hunk
                    if (currentHunk.lines.Count > 0)
                    {
                        hunks.Add(currentHunk);
                    }
                    currentHunk = (leftLine, 0, rightLine, 0, new List<string>());
                }
            }
            else
            {
                unchangedCount = 0;

                if (currentHunk.lines.Count == 0)
                {
                    // Start new hunk with context
                    currentHunk.leftStart = Math.Max(1, leftLine - contextLines);
                    currentHunk.rightStart = Math.Max(1, rightLine - contextLines);
                }

                if (changeType == ChangeType.Added)
                {
                    currentHunk.lines.Add($"+{line.RightContent ?? string.Empty}");
                    currentHunk.rightCount++;
                }
                else if (changeType == ChangeType.Deleted)
                {
                    currentHunk.lines.Add($"-{line.LeftContent ?? string.Empty}");
                    currentHunk.leftCount++;
                }
                else if (changeType == ChangeType.Modified)
                {
                    currentHunk.lines.Add($"-{line.LeftContent ?? string.Empty}");
                    currentHunk.lines.Add($"+{line.RightContent ?? string.Empty}");
                    currentHunk.leftCount++;
                    currentHunk.rightCount++;
                }
            }

            if (!string.IsNullOrEmpty(line.LeftContent)) leftLine++;
            if (!string.IsNullOrEmpty(line.RightContent)) rightLine++;
        }

        if (currentHunk.lines.Count > 0)
        {
            hunks.Add(currentHunk);
        }

        // Write hunks
        foreach (var hunk in hunks)
        {
            sb.AppendLine($"@@ -{hunk.leftStart},{hunk.leftCount} +{hunk.rightStart},{hunk.rightCount} @@");
            foreach (var line in hunk.lines)
            {
                sb.AppendLine(line);
            }
        }

        return sb.ToString();
    }

    private static Encoding DetectEncoding(string filePath)
    {
        // Detect encoding by reading BOM
        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        reader.Peek(); // Trigger encoding detection
        return reader.CurrentEncoding;
    }

    private static bool ValidateFilePath(string filePath)
    {
        try
        {
            // Basic validation: ensure path is rooted and doesn't contain suspicious patterns
            if (string.IsNullOrWhiteSpace(filePath))
                return false;

            var fullPath = Path.GetFullPath(filePath);

            // Check for directory traversal attempts
            if (fullPath.Contains("..", StringComparison.Ordinal))
                return false;

            // Verify file exists
            return File.Exists(fullPath);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Sanitize file paths for logging to avoid leaking sensitive information
    /// </summary>
    private static string SanitizeForLog(string path)
    {
        try
        {
            // Only log filename, not full path to avoid exposing user directory structure
            return Path.GetFileName(path) ?? "<unknown>";
        }
        catch
        {
            return "<invalid-path>";
        }
    }
}

#pragma warning disable CS0067
public class RelayCommand : ICommand
{
    private readonly Action<object?> _execute;
    private readonly Func<object?, bool>? _canExecute;

    public event EventHandler? CanExecuteChanged;

    public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public bool CanExecute(object? parameter) => _canExecute?.Invoke(parameter) ?? true;

    public void Execute(object? parameter) => _execute(parameter);
}

public class AsyncCommand : ICommand
{
    private readonly Func<Task> _execute;
    private bool _isExecuting;

    public event EventHandler? CanExecuteChanged;

    public AsyncCommand(Func<Task> execute)
    {
        _execute = execute;
    }

    public bool CanExecute(object? parameter) => !_isExecuting;

    public async void Execute(object? parameter)
    {
        _isExecuting = true;
        CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        try
        {
            await _execute();
        }
        finally
        {
            _isExecuting = false;
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}

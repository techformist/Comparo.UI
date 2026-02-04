using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Comparo.UI.Avalonia.ViewModels;

public enum WhitespaceHandling
{
    Ignore,
    Trim,
    Preserve
}

public class SettingsViewModel : INotifyPropertyChanged
{
    private bool _jsonPropertyOrderSensitive;
    private bool _xmlAttributeOrderSensitive;
    private WhitespaceHandling _whitespaceHandling;
    private string _ignorePatterns = string.Empty;

    public bool JsonPropertyOrderSensitive
    {
        get => _jsonPropertyOrderSensitive;
        set { _jsonPropertyOrderSensitive = value; OnPropertyChanged(); }
    }

    public bool XmlAttributeOrderSensitive
    {
        get => _xmlAttributeOrderSensitive;
        set { _xmlAttributeOrderSensitive = value; OnPropertyChanged(); }
    }

    public WhitespaceHandling WhitespaceHandling
    {
        get => _whitespaceHandling;
        set { _whitespaceHandling = value; OnPropertyChanged(); }
    }

    public string IgnorePatterns
    {
        get => _ignorePatterns;
        set { _ignorePatterns = value; OnPropertyChanged(); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

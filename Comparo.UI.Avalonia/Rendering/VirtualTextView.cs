using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Comparo.UI.Common.Highlighting;

namespace Comparo.UI.Common.Rendering;

public class VirtualTextView : Control
{
    public static readonly StyledProperty<IEnumerable<string>> LinesProperty =
        AvaloniaProperty.Register<VirtualTextView, IEnumerable<string>>(nameof(Lines), new List<string>());
    public static readonly StyledProperty<string?> FileExtensionProperty =
        AvaloniaProperty.Register<VirtualTextView, string?>(nameof(FileExtension), ".txt");

    private readonly List<string> _lines = new();
    private readonly Dictionary<int, FormattedText> _lineCache = new();
    private double _verticalOffset;

    public static readonly StyledProperty<double> LineHeightProperty =
        AvaloniaProperty.Register<VirtualTextView, double>(nameof(LineHeight), defaultValue: 20.0);

    public static readonly StyledProperty<double> ViewportHeightProperty =
        AvaloniaProperty.Register<VirtualTextView, double>(nameof(ViewportHeight), defaultValue: 600.0);

    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        AvaloniaProperty.Register<VirtualTextView, IBrush?>(nameof(Foreground), defaultValue: Brushes.White);

    public double LineHeight
    {
        get => GetValue(LineHeightProperty);
        set => SetValue(LineHeightProperty, value);
    }

    public double ViewportHeight
    {
        get => GetValue(ViewportHeightProperty);
        set => SetValue(ViewportHeightProperty, value);
    }

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    public int ViewportLineStart { get; private set; }

    public int ViewportLineEnd { get; private set; }

    public int LineCount => _lines.Count;

    public double TotalHeight => _lines.Count * LineHeight;

    public IEnumerable<string> Lines
    {
        get => GetValue(LinesProperty);
        set => SetValue(LinesProperty, value);
    }

    public string? FileExtension
    {
        get => GetValue(FileExtensionProperty);
        set => SetValue(FileExtensionProperty, value);
    }

    public VirtualTextView()
    {
        ClipToBounds = true;
        LinesProperty.Changed.AddClassHandler<VirtualTextView>((x, _) => x.OnLinesChanged());
    }

    private void OnLinesChanged()
    {
        _lines.Clear();
        if (Lines != null) _lines.AddRange(Lines);
        _lineCache.Clear();
        UpdateViewport();
        InvalidateVisual();
    }

    public void UpdateViewport()
    {
        var startLine = (int)(_verticalOffset / LineHeight);
        var visibleLines = (int)Math.Ceiling(ViewportHeight / LineHeight);
        var endLine = Math.Min(startLine + visibleLines, _lines.Count);

        ViewportLineStart = Math.Max(0, startLine);
        ViewportLineEnd = Math.Max(0, endLine);
    }

    public void SetVerticalOffset(double offset)
    {
        _verticalOffset = Math.Max(0, Math.Min(offset, TotalHeight - ViewportHeight));
        UpdateViewport();
        InvalidateVisual();
    }

    public void ScrollToLine(int lineNumber)
    {
        var targetOffset = lineNumber * LineHeight - (ViewportHeight / 2);
        SetVerticalOffset(targetOffset);
    }

    public void RefreshRendering()
    {
        _lineCache.Clear();
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var background = new SolidColorBrush(Colors.Transparent);
        context.FillRectangle(background, Bounds);

        var yPos = -(double)((int)(_verticalOffset / LineHeight) * LineHeight) + (_verticalOffset % LineHeight);

        for (var i = ViewportLineStart; i < ViewportLineEnd; i++)
        {
            if (i < 0 || i >= _lines.Count)
                continue;

            var line = _lines[i];
            var text = GetFormattedText(line, i);

            context.DrawText(text, new global::Avalonia.Point(0, yPos));
            yPos += LineHeight;
        }
    }

    private FormattedText GetFormattedText(string line, int lineNumber)
    {
        if (_lineCache.TryGetValue(lineNumber, out var cachedText))
            return cachedText;

        var typeface = new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Normal);
        var formattedText = new FormattedText(
            line,
            System.Globalization.CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            typeface,
            LineHeight * 0.8,
            Foreground);

        // Apply syntax highlighting per line
        var ext = FileExtension ?? ".txt";
        var tokens = SyntaxHighlighter.Highlight(line, ext);
        var theme = ThemeManager.GetTheme();

        foreach (var token in tokens)
        {
            var brush = token.TokenType switch
            {
                TokenType.Key => new SolidColorBrush(theme.Key),
                TokenType.String => new SolidColorBrush(theme.String),
                TokenType.Number => new SolidColorBrush(theme.Number),
                TokenType.Boolean => new SolidColorBrush(theme.Boolean),
                TokenType.Tag => new SolidColorBrush(theme.Tag),
                TokenType.Attribute => new SolidColorBrush(theme.Attribute),
                TokenType.Content => new SolidColorBrush(theme.Content),
                _ => null
            };

            if (brush != null)
            {
                var start = Math.Clamp(token.StartIndex, 0, line.Length);
                var length = Math.Clamp(token.Length, 0, Math.Max(0, line.Length - start));
                formattedText.SetForegroundBrush(brush, start, length);
            }
        }

        _lineCache[lineNumber] = formattedText;
        return formattedText;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == LineHeightProperty || change.Property == ViewportHeightProperty)
        {
            _lineCache.Clear();
            UpdateViewport();
            InvalidateVisual();
        }
    }
}

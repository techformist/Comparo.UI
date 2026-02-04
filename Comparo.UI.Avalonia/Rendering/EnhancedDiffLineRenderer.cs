using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Comparo.Core.DiffModels;

namespace Comparo.UI.Common.Rendering;

public class EnhancedDiffLineRenderer
{
    private readonly IDiffColorScheme _colorScheme;
    private readonly InlineDiffRenderer _inlineDiffRenderer;
    private readonly JsonInlineHighlighter _jsonHighlighter;
    private readonly XmlInlineHighlighter _xmlHighlighter;
    private readonly ReorderedHighlighter _reorderedHighlighter;
    private readonly LineRenderCache<int, FormattedText> _leftLineCache;
    private readonly LineRenderCache<int, FormattedText> _rightLineCache;

    public EnhancedDiffLineRenderer(IDiffColorScheme colorScheme)
    {
        _colorScheme = colorScheme;
        _inlineDiffRenderer = new InlineDiffRenderer(colorScheme);
        _jsonHighlighter = new JsonInlineHighlighter(_inlineDiffRenderer);
        _xmlHighlighter = new XmlInlineHighlighter(_inlineDiffRenderer);
        _reorderedHighlighter = new ReorderedHighlighter(colorScheme);
        _leftLineCache = new LineRenderCache<int, FormattedText>(500);
        _rightLineCache = new LineRenderCache<int, FormattedText>(500);
    }

    public FormattedText RenderLine(
        SideBySideDiffLine line,
        bool isLeftSide,
        double fontSize,
        Typeface typeface,
        IBrush defaultForeground,
        bool useInlineDiff = true,
        bool isJsonContent = false,
        bool isXmlContent = false)
    {
        var content = isLeftSide ? line.LeftContent : line.RightContent;
        var cache = isLeftSide ? _leftLineCache : _rightLineCache;
        var lineKey = GetLineKey(line, isLeftSide);

        return cache.GetOrAdd(lineKey, _ => RenderLineInternal(line, isLeftSide, fontSize, typeface, defaultForeground, useInlineDiff, isJsonContent, isXmlContent));
    }

    private FormattedText RenderLineInternal(
        SideBySideDiffLine line,
        bool isLeftSide,
        double fontSize,
        Typeface typeface,
        IBrush defaultForeground,
        bool useInlineDiff,
        bool isJsonContent,
        bool isXmlContent)
    {
        var content = isLeftSide ? line.LeftContent : line.RightContent;

        FormattedText formattedText;

        if (useInlineDiff && line.ChangeType != ChangeType.Unchanged && line.ChangeType != ChangeType.Added && line.ChangeType != ChangeType.Deleted)
        {
            if (isJsonContent && !isLeftSide && line.LeftContent != line.RightContent)
            {
                var segments = _jsonHighlighter.HighlightJsonChanges(line.LeftContent, line.RightContent);
                formattedText = RenderSegments(content, segments, fontSize, typeface, defaultForeground);
            }
            else if (isXmlContent && !isLeftSide && line.LeftContent != line.RightContent)
            {
                var segments = _xmlHighlighter.HighlightXmlChanges(line.LeftContent, line.RightContent);
                formattedText = RenderSegments(content, segments, fontSize, typeface, defaultForeground);
            }
            else if (!isLeftSide && !string.IsNullOrEmpty(line.LeftContent) && !string.IsNullOrEmpty(line.RightContent))
            {
                var segments = _inlineDiffRenderer.ComputeCharacterDiff(line.LeftContent, line.RightContent);
                formattedText = RenderSegments(content, segments, fontSize, typeface, defaultForeground);
            }
            else
            {
                formattedText = RenderSimpleLine(content, line.ChangeType, fontSize, typeface, defaultForeground);
            }
        }
        else
        {
            formattedText = RenderSimpleLine(content, line.ChangeType, fontSize, typeface, defaultForeground);
        }

        return formattedText;
    }

    public IBrush GetLineBackground(SideBySideDiffLine line, bool isLeftSide)
    {
        if (line.ChangeType == ChangeType.Reordered)
        {
            var color = _colorScheme.Reordered;
            return new SolidColorBrush(color);
        }

        if (line.ChangeType == ChangeType.Unchanged)
            return new SolidColorBrush(Colors.Transparent);

        var backgroundColor = line.ChangeType switch
        {
            ChangeType.Added => _colorScheme.Added,
            ChangeType.Deleted => _colorScheme.Removed,
            ChangeType.Modified => _colorScheme.Modified,
            _ => Colors.Transparent
        };

        return new SolidColorBrush(backgroundColor);
    }

    public void RenderReorderedBackground(
        DrawingContext context,
        Rect bounds,
        SideBySideDiffLine line,
        bool isLeftSide)
    {
        if (line.ChangeType != ChangeType.Reordered)
            return;

        _reorderedHighlighter.DrawReorderIndicators(context, bounds, isLeftSide);
    }

    public string? GetReorderTooltip(SideBySideDiffLine line)
    {
        if (line.ChangeType != ChangeType.Reordered)
            return null;

        return _reorderedHighlighter.GetReorderTooltip(
            line.LeftLineNumber ?? 0,
            line.RightLineNumber ?? 0);
    }

    private FormattedText RenderSimpleLine(
        string content,
        ChangeType changeType,
        double fontSize,
        Typeface typeface,
        IBrush defaultForeground)
    {
        var formattedText = new FormattedText(
            content,
            System.Globalization.CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            typeface,
            fontSize,
            defaultForeground);

        if (changeType != ChangeType.Unchanged)
        {
            var color = changeType switch
            {
                ChangeType.Added => _colorScheme.Added,
                ChangeType.Deleted => _colorScheme.Removed,
                ChangeType.Modified => _colorScheme.Modified,
                ChangeType.Reordered => _colorScheme.Reordered,
                _ => Colors.Transparent
            };

            if (color != Colors.Transparent)
            {
                formattedText.SetForegroundBrush(new SolidColorBrush(color), 0, content.Length);
            }
        }

        return formattedText;
    }

    private FormattedText RenderSegments(
        string content,
        List<InlineDiffSegment> segments,
        double fontSize,
        Typeface typeface,
        IBrush defaultForeground)
    {
        var formattedText = new FormattedText(
            content,
            System.Globalization.CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            typeface,
            fontSize,
            defaultForeground);

        foreach (var segment in segments)
        {
            var color = segment.ChangeType switch
            {
                ChangeType.Added => _colorScheme.Added,
                ChangeType.Deleted => _colorScheme.Removed,
                ChangeType.Modified => _colorScheme.Modified,
                ChangeType.Reordered => _colorScheme.Reordered,
                _ => Colors.Transparent
            };

            if (color != Colors.Transparent)
            {
                formattedText.SetForegroundBrush(new SolidColorBrush(color), segment.StartIndex, segment.EndIndex - segment.StartIndex);
            }
        }

        return formattedText;
    }

    private int GetLineKey(SideBySideDiffLine line, bool isLeftSide)
    {
        var content = isLeftSide ? line.LeftContent : line.RightContent;
        var hash = HashCode.Combine(
            content.GetHashCode(),
            (int)line.ChangeType,
            isLeftSide ? 1 : 0);

        return hash;
    }

    public void ClearCache()
    {
        _leftLineCache.Clear();
        _rightLineCache.Clear();
    }
}

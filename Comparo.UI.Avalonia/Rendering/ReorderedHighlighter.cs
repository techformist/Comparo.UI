using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Comparo.Core.DiffModels;

namespace Comparo.UI.Common.Rendering;

public class ReorderedHighlighter
{
    private readonly IDiffColorScheme _colorScheme;

    public ReorderedHighlighter(IDiffColorScheme colorScheme)
    {
        _colorScheme = colorScheme;
    }

    public ISolidColorBrush GetReorderedBackground()
    {
        return new SolidColorBrush(_colorScheme.Reordered);
    }

    public string GetReorderTooltip(SideBySideDiffLine line, string oldPosition, string newPosition)
    {
        return $"Moved from {oldPosition} to {newPosition}";
    }

    public string GetReorderTooltip(int oldLine, int newLine)
    {
        return $"Moved from line {oldLine} to line {newLine}";
    }

    public bool IsReordered(SideBySideDiffLine line)
    {
        return line.ChangeType == ChangeType.Reordered;
    }

    public void DrawReorderIndicators(DrawingContext context, Rect bounds, bool isLeftSide)
    {
        var indicatorColor = new SolidColorBrush(_colorScheme.Reordered);
        var indicatorWidth = 4.0;

        var indicatorRect = new Rect(
            isLeftSide ? bounds.Right - indicatorWidth : bounds.Left,
            bounds.Top,
            indicatorWidth,
            bounds.Height);

        context.FillRectangle(indicatorColor, indicatorRect);
    }

    public void DrawConnectionArrow(DrawingContext context, Point startPoint, Point endPoint, Color arrowColor)
    {
        var pen = new Pen(new SolidColorBrush(arrowColor), 2);
        var arrowSize = 10;
        var angle = Math.Atan2(endPoint.Y - startPoint.Y, endPoint.X - startPoint.X);

        context.DrawLine(pen, startPoint, endPoint);

        var arrowHead = new StreamGeometry();
        using (var context2 = arrowHead.Open())
        {
            var tip = endPoint;
            var left = new Point(
                endPoint.X - arrowSize * Math.Cos(angle - Math.PI / 6),
                endPoint.Y - arrowSize * Math.Sin(angle - Math.PI / 6));
            var right = new Point(
                endPoint.X - arrowSize * Math.Cos(angle + Math.PI / 6),
                endPoint.Y - arrowSize * Math.Sin(angle + Math.PI / 6));

            context2.BeginFigure(tip, true);
            context2.LineTo(left);
            context2.LineTo(right);
            context2.EndFigure(true);
        }

        context.DrawGeometry(new SolidColorBrush(arrowColor), pen, arrowHead);
    }
}

public class ReorderedItemInfo
{
    public int OldIndex { get; set; }
    public int NewIndex { get; set; }
    public string? Content { get; set; }
    public string? SemanticPath { get; set; }

    public ReorderedItemInfo(int oldIndex, int newIndex, string? content = null, string? semanticPath = null)
    {
        OldIndex = oldIndex;
        NewIndex = newIndex;
        Content = content;
        SemanticPath = semanticPath;
    }
}

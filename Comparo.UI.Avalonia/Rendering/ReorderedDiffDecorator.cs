using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Comparo.Core.DiffModels;

namespace Comparo.UI.Common.Rendering;

public class ReorderedDiffDecorator : Control
{
    private readonly SideBySideModel _model;
    private readonly IDiffColorScheme _colorScheme;
    private readonly ReorderedHighlighter _highlighter;
    private readonly List<ReorderedItemInfo> _reorderedItems;
    private double _lineHeight = 20.0;
    private double _verticalOffset = 0.0;

    public static readonly StyledProperty<double> LineHeightProperty =
        AvaloniaProperty.Register<ReorderedDiffDecorator, double>(nameof(LineHeight), defaultValue: 20.0);

    public double LineHeight
    {
        get => GetValue(LineHeightProperty);
        set => SetValue(LineHeightProperty, value);
    }

    public ReorderedDiffDecorator(SideBySideModel model, IDiffColorScheme colorScheme)
    {
        _model = model;
        _colorScheme = colorScheme;
        _highlighter = new ReorderedHighlighter(colorScheme);
        _reorderedItems = ExtractReorderedItems();
        ClipToBounds = true;
    }

    private List<ReorderedItemInfo> ExtractReorderedItems()
    {
        var reordered = new List<ReorderedItemInfo>();
        int index = 0;

        foreach (var line in _model.Lines)
        {
            if (line.ChangeType == ChangeType.Reordered)
            {
                reordered.Add(new ReorderedItemInfo(
                    line.LeftLineNumber ?? -1,
                    line.RightLineNumber ?? -1,
                    line.RightContent,
                    line.SemanticPath));
            }
            index++;
        }

        return reordered;
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        foreach (var item in _reorderedItems)
        {
            var rect = GetReorderedItemRect(item);
            if (rect != default(Rect))
            {
                _highlighter.DrawReorderIndicators(context, rect, item.OldIndex < item.NewIndex);
            }
        }
    }

    private Rect GetReorderedItemRect(ReorderedItemInfo item)
    {
        var yPosition = (item.NewIndex - 1) * _lineHeight - _verticalOffset;

        if (yPosition < -_lineHeight || yPosition > Bounds.Height)
        {
            return new Rect(0, 0, 0, 0);
        }

        return new Rect(0, yPosition, Bounds.Width, _lineHeight);
    }

    public void SetVerticalOffset(double offset)
    {
        _verticalOffset = Math.Max(0, offset);
        InvalidateVisual();
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);

        var position = e.GetPosition(this);
        var lineIndex = (int)((position.Y + _verticalOffset) / _lineHeight);

        if (lineIndex >= 0 && lineIndex < _model.Lines.Count)
        {
            var line = _model.Lines[lineIndex];
            if (line.ChangeType == ChangeType.Reordered)
            {
                var reorderedItem = _reorderedItems.FirstOrDefault(r => r.NewIndex == line.RightLineNumber);
                if (reorderedItem != null)
                {
                    ToolTip.SetTip(this, _highlighter.GetReorderTooltip(reorderedItem.OldIndex, reorderedItem.NewIndex));
                }
            }
            else
            {
                ToolTip.SetTip(this, null);
            }
        }
    }
}

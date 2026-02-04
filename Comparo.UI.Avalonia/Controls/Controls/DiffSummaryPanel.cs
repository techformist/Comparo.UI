using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Comparo.Core.DiffModels;
using Comparo.UI.Common.Rendering;

namespace Comparo.UI.Common.Controls;

public class DiffSummaryPanel : Control
{
    private SideBySideModel? _model;
    private readonly IDiffColorScheme _colorScheme;

    public static readonly StyledProperty<int> AddedCountProperty =
        AvaloniaProperty.Register<DiffSummaryPanel, int>(nameof(AddedCount), defaultValue: 0);

    public static readonly StyledProperty<int> DeletedCountProperty =
        AvaloniaProperty.Register<DiffSummaryPanel, int>(nameof(DeletedCount), defaultValue: 0);

    public static readonly StyledProperty<int> ModifiedCountProperty =
        AvaloniaProperty.Register<DiffSummaryPanel, int>(nameof(ModifiedCount), defaultValue: 0);

    public static readonly StyledProperty<int> ReorderedCountProperty =
        AvaloniaProperty.Register<DiffSummaryPanel, int>(nameof(ReorderedCount), defaultValue: 0);

    public int AddedCount
    {
        get => GetValue(AddedCountProperty);
        set => SetValue(AddedCountProperty, value);
    }

    public int DeletedCount
    {
        get => GetValue(DeletedCountProperty);
        set => SetValue(DeletedCountProperty, value);
    }

    public int ModifiedCount
    {
        get => GetValue(ModifiedCountProperty);
        set => SetValue(ModifiedCountProperty, value);
    }

    public int ReorderedCount
    {
        get => GetValue(ReorderedCountProperty);
        set => SetValue(ReorderedCountProperty, value);
    }

    public int TotalChanges => AddedCount + DeletedCount + ModifiedCount + ReorderedCount;

    public DiffSummaryPanel(IDiffColorScheme colorScheme)
    {
        _colorScheme = colorScheme;
    }

    public void SetModel(SideBySideModel model)
    {
        _model = model;
        AddedCount = model.AddedCount;
        DeletedCount = model.DeletedCount;
        ModifiedCount = model.ModifiedCount;
        ReorderedCount = model.ReorderedCount;
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var background = new SolidColorBrush(Color.Parse("#2d2d2d"));
        context.FillRectangle(background, Bounds);

        var yPosition = 10.0;
        var xPosition = 10.0;
        var itemHeight = 24.0;
        var spacing = 8.0;

        DrawSummaryItem(context, "Added", AddedCount, _colorScheme.Added, ref xPosition, ref yPosition, itemHeight, spacing);
        DrawSummaryItem(context, "Deleted", DeletedCount, _colorScheme.Removed, ref xPosition, ref yPosition, itemHeight, spacing);
        DrawSummaryItem(context, "Modified", ModifiedCount, _colorScheme.Modified, ref xPosition, ref yPosition, itemHeight, spacing);
        DrawSummaryItem(context, "Reordered", ReorderedCount, _colorScheme.Reordered, ref xPosition, ref yPosition, itemHeight, spacing);

        DrawTotalSummary(context, ref xPosition, ref yPosition);
    }

    private void DrawSummaryItem(DrawingContext context, string label, int count, Color color, ref double x, ref double y, double height, double spacing)
    {
        var text = $"{label}: {count}";
        var typeface = new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Bold);
        var formattedText = new FormattedText(
            text,
            System.Globalization.CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            typeface,
            14.0,
            new SolidColorBrush(Colors.White));

        var indicatorSize = 12.0;
        var indicatorRect = new Rect(x, y + (height - indicatorSize) / 2, indicatorSize, indicatorSize);

        context.FillRectangle(new SolidColorBrush(color), indicatorRect);

        var textPosition = new Point(x + indicatorSize + spacing, y + (height - formattedText.Height) / 2);
        context.DrawText(formattedText, textPosition);

        x += indicatorSize + spacing + formattedText.Width + spacing * 2;
    }

    private void DrawTotalSummary(DrawingContext context, ref double x, ref double y)
    {
        var totalText = $"Total: {TotalChanges} change{(TotalChanges != 1 ? "s" : "")}";
        var typeface = new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Bold);
        var formattedText = new FormattedText(
            totalText,
            System.Globalization.CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            typeface,
            14.0,
            new SolidColorBrush(Colors.LightGray));

        var textPosition = new Point(x, y + (24 - formattedText.Height) / 2);
        context.DrawText(formattedText, textPosition);
    }
}

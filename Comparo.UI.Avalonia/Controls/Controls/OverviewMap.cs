using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Comparo.Core.DiffModels;
using Comparo.UI.Common.Rendering;

namespace Comparo.UI.Common.Controls;

public class DiffMapRegion
{
    public int StartLine { get; set; }
    public int EndLine { get; set; }
    public ChangeType ChangeType { get; set; }
    public Rect MapRect { get; set; }

    public DiffMapRegion(int startLine, int endLine, ChangeType changeType)
    {
        StartLine = startLine;
        EndLine = endLine;
        ChangeType = changeType;
        MapRect = new Rect(0, 0, 0, 0);
    }
}

public class OverviewMap : Control
{
    public static readonly StyledProperty<SideBySideModel?> ModelProperty =
        AvaloniaProperty.Register<OverviewMap, SideBySideModel?>(nameof(Model));
    public OverviewMap() : this(Comparo.UI.Common.Rendering.DiffColorScheme.DarkTheme) { }
    private readonly IDiffColorScheme _colorScheme;
    private readonly List<DiffMapRegion> _diffRegions;
    private double _totalLines;

    public static readonly StyledProperty<double> LineHeightProperty =
        AvaloniaProperty.Register<OverviewMap, double>(nameof(LineHeight), defaultValue: 20.0);

    public static readonly StyledProperty<double> ViewportHeightProperty =
        AvaloniaProperty.Register<OverviewMap, double>(nameof(ViewportHeight), defaultValue: 600.0);

    public static readonly StyledProperty<double> ViewportScrollPositionProperty =
        AvaloniaProperty.Register<OverviewMap, double>(nameof(ViewportScrollPosition), defaultValue: 0.0);

    public SideBySideModel? Model
    {
        get => GetValue(ModelProperty);
        set => SetValue(ModelProperty, value);
    }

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

    public double ViewportScrollPosition
    {
        get => GetValue(ViewportScrollPositionProperty);
        set => SetValue(ViewportScrollPositionProperty, value);
    }

    public event EventHandler<int>? RegionClicked;

    public OverviewMap(IDiffColorScheme colorScheme)
    {
        _colorScheme = colorScheme;
        _diffRegions = new List<DiffMapRegion>();
        ClipToBounds = true;
        PointerPressed += OnPointerPressed;
        PointerMoved += OnPointerMoved;
        ModelProperty.Changed.AddClassHandler<OverviewMap>((x, _) => x.OnModelChanged());
    }

    private void OnModelChanged()
    {
        _totalLines = Model?.Lines.Count ?? 0;
        UpdateDiffRegions();
        InvalidateVisual();
    }

    private void UpdateDiffRegions()
    {
        if (Model == null)
            return;

        _diffRegions.Clear();

        int startLine = -1;
        ChangeType currentType = ChangeType.Unchanged;

        for (int i = 0; i < Model.Lines.Count; i++)
        {
            var line = Model.Lines[i];

            if (line.ChangeType != ChangeType.Unchanged)
            {
                if (startLine == -1 || line.ChangeType != currentType)
                {
                    if (startLine != -1)
                    {
                        _diffRegions.Add(new DiffMapRegion(startLine, i - 1, currentType));
                    }

                    startLine = i;
                    currentType = line.ChangeType;
                }
            }
            else
            {
                if (startLine != -1)
                {
                    _diffRegions.Add(new DiffMapRegion(startLine, i - 1, currentType));
                    startLine = -1;
                }
            }
        }

        if (startLine != -1)
        {
            _diffRegions.Add(new DiffMapRegion(startLine, Model.Lines.Count - 1, currentType));
        }

        ScaleRegionsToMap();
    }

    private void ScaleRegionsToMap()
    {
        var mapHeight = Bounds.Height;
        var scale = _totalLines > 0 ? mapHeight / _totalLines : 0;

        foreach (var region in _diffRegions)
        {
            var y = region.StartLine * scale;
            var height = (region.EndLine - region.StartLine + 1) * scale;

            region.MapRect = new Rect(0, Math.Max(0, y), Bounds.Width, Math.Max(1, height));
        }
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var background = new SolidColorBrush(Color.Parse("#2d2d2d"));
        context.FillRectangle(background, Bounds);

        if (Model == null || _diffRegions.Count == 0)
            return;

        foreach (var region in _diffRegions)
        {
            var color = region.ChangeType switch
            {
                ChangeType.Added => _colorScheme.Added,
                ChangeType.Deleted => _colorScheme.Removed,
                ChangeType.Modified => _colorScheme.Modified,
                ChangeType.Reordered => _colorScheme.Reordered,
                _ => Colors.Transparent
            };

            if (color != Colors.Transparent)
            {
                var brush = new SolidColorBrush(color);
                context.FillRectangle(brush, region.MapRect);
            }
        }

        DrawViewportIndicator(context);
    }

    private void DrawViewportIndicator(DrawingContext context)
    {
        if (_totalLines == 0)
            return;

        var mapHeight = Bounds.Height;
        var scale = mapHeight / _totalLines;

        var viewportY = (ViewportScrollPosition / LineHeight) * scale;
        var viewportHeight = (ViewportHeight / LineHeight) * scale;

        var viewportRect = new Rect(
            0,
            Math.Max(0, viewportY),
            Bounds.Width,
            Math.Min(mapHeight - Math.Max(0, viewportY), Math.Max(1, viewportHeight)));

        var viewportBrush = new SolidColorBrush(Color.FromArgb(150, 255, 255, 255));
        context.FillRectangle(viewportBrush, viewportRect);
        context.DrawRectangle(new SolidColorBrush(Colors.White), null, viewportRect);
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (Model == null)
            return;

        var position = e.GetPosition(this);
        var clickedRegion = FindRegionAtPosition(position);

        if (clickedRegion != null)
        {
            RegionClicked?.Invoke(this, clickedRegion.StartLine);
        }
        else
        {
            var mapHeight = Bounds.Height;
            var scale = mapHeight / _totalLines;
            var targetLine = (int)(position.Y / scale);
            RegionClicked?.Invoke(this, targetLine);
        }
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (Model == null)
            return;

        var position = e.GetPosition(this);
        var region = FindRegionAtPosition(position);

        if (region != null)
        {
            Cursor = new Cursor(StandardCursorType.Hand);

            var tooltip = GetRegionTooltip(region);
            ToolTip.SetTip(this, tooltip);
        }
        else
        {
            Cursor = Cursor.Default;
            ToolTip.SetTip(this, null);
        }
    }

    private DiffMapRegion? FindRegionAtPosition(Point position)
    {
        return _diffRegions.FirstOrDefault(r => r.MapRect.Contains(position));
    }

    private string GetRegionTooltip(DiffMapRegion region)
    {
        var changeType = region.ChangeType.ToString();
        var lineCount = region.EndLine - region.StartLine + 1;

        return $"{changeType} ({lineCount} line{(lineCount > 1 ? "s" : "")}) - Lines {region.StartLine + 1} to {region.EndLine + 1}";
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == LineHeightProperty ||
            change.Property == ViewportHeightProperty ||
            change.Property == ViewportScrollPositionProperty ||
            change.Property == BoundsProperty)
        {
            ScaleRegionsToMap();
            InvalidateVisual();
        }
    }

    public void UpdateViewportScroll(double scrollPosition)
    {
        ViewportScrollPosition = scrollPosition;
    }
}

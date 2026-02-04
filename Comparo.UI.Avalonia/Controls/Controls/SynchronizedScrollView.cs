using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;

namespace Comparo.UI.Common.Controls;

public class SynchronizedScrollView : Panel
{
    private ScrollViewer? _leftScrollViewer;
    private ScrollViewer? _rightScrollViewer;
    private bool _isSynchronizing;

    public static readonly StyledProperty<Control?> LeftViewProperty =
        AvaloniaProperty.Register<SynchronizedScrollView, Control?>(nameof(LeftView));

    public static readonly StyledProperty<Control?> RightViewProperty =
        AvaloniaProperty.Register<SynchronizedScrollView, Control?>(nameof(RightView));
    public static readonly StyledProperty<double> ScrollPercentProperty =
        AvaloniaProperty.Register<SynchronizedScrollView, double>(nameof(ScrollPercent), defaultValue: 0d);

    public Control? LeftView
    {
        get => GetValue(LeftViewProperty);
        set => SetValue(LeftViewProperty, value);
    }

    public Control? RightView
    {
        get => GetValue(RightViewProperty);
        set => SetValue(RightViewProperty, value);
    }

    /// <summary>
    /// Normalized scroll position (0-1) shared between both panes.
    /// </summary>
    public double ScrollPercent
    {
        get => GetValue(ScrollPercentProperty);
        set => SetValue(ScrollPercentProperty, value);
    }

    static SynchronizedScrollView()
    {
        LeftViewProperty.Changed.AddClassHandler<SynchronizedScrollView>((x, e) => x.OnLeftViewChanged());
        RightViewProperty.Changed.AddClassHandler<SynchronizedScrollView>((x, e) => x.OnRightViewChanged());
        ScrollPercentProperty.Changed.AddClassHandler<SynchronizedScrollView>((x, e) => x.OnScrollPercentChanged());
    }

    protected override void OnInitialized()
    {
        base.OnInitialized();
        UpdateChildren();
    }

    private void OnLeftViewChanged()
    {
        UpdateChildren();
    }

    private void OnRightViewChanged()
    {
        UpdateChildren();
    }

    private void UpdateChildren()
    {
        Children.Clear();

        var leftPanel = CreatePanel(LeftView, "Left");
        var rightPanel = CreatePanel(RightView, "Right");

        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,*")
        };

        Grid.SetColumn(leftPanel, 0);
        Grid.SetColumn(rightPanel, 1);

        grid.Children.Add(leftPanel);
        grid.Children.Add(rightPanel);

        Children.Add(grid);
    }

    private Decorator CreatePanel(Control? content, string name)
    {
        var scrollViewer = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };

        scrollViewer.ScrollChanged += (s, e) => OnScrollChanged(scrollViewer, name);

        if (name == "Left")
        {
            _leftScrollViewer = scrollViewer;
        }
        else
        {
            _rightScrollViewer = scrollViewer;
        }

        if (content != null)
        {
            scrollViewer.Content = content;
        }

        return new Decorator { Child = scrollViewer };
    }

    private void OnScrollChanged(ScrollViewer source, string sourceName)
    {
        if (_isSynchronizing)
            return;

        _isSynchronizing = true;

        try
        {
            var target = sourceName == "Left" ? _rightScrollViewer : _leftScrollViewer;

            if (target != null)
            {
                target.Offset = new Vector(source.Offset.X, source.Offset.Y);
            }

            // Update external percent
            var maxOffset = Math.Max(1, source.Extent.Height - source.Viewport.Height);
            var percent = maxOffset <= 0 ? 0 : source.Offset.Y / maxOffset;
            ScrollPercent = Math.Clamp(percent, 0, 1);
        }
        finally
        {
            _isSynchronizing = false;
        }
    }

    private void OnScrollPercentChanged()
    {
        if (_isSynchronizing)
            return;

        _isSynchronizing = true;
        try
        {
            var percent = Math.Clamp(ScrollPercent, 0, 1);

            void Apply(ScrollViewer? sv)
            {
                if (sv == null) return;
                var maxOffset = Math.Max(0, sv.Extent.Height - sv.Viewport.Height);
                sv.Offset = new Vector(sv.Offset.X, percent * maxOffset);
            }

            Apply(_leftScrollViewer);
            Apply(_rightScrollViewer);
        }
        finally
        {
            _isSynchronizing = false;
        }
    }

    public void ScrollToLine(int leftLine, int rightLine)
    {
        var lineHeight = 20.0;

        if (_leftScrollViewer != null)
        {
            _leftScrollViewer.Offset = new Vector(_leftScrollViewer.Offset.X, leftLine * lineHeight);
        }

        if (_rightScrollViewer != null)
        {
            _rightScrollViewer.Offset = new Vector(_rightScrollViewer.Offset.X, rightLine * lineHeight);
        }
    }

    public void ScrollToTop()
    {
        if (_leftScrollViewer != null)
        {
            _leftScrollViewer.Offset = new Vector(_leftScrollViewer.Offset.X, 0);
        }

        if (_rightScrollViewer != null)
        {
            _rightScrollViewer.Offset = new Vector(_rightScrollViewer.Offset.X, 0);
        }
    }

    public void ScrollToBottom()
    {
        if (_leftScrollViewer != null && _leftScrollViewer.Extent.Height > _leftScrollViewer.Viewport.Height)
        {
            _leftScrollViewer.Offset = new Vector(_leftScrollViewer.Offset.X, _leftScrollViewer.Extent.Height - _leftScrollViewer.Viewport.Height);
        }

        if (_rightScrollViewer != null && _rightScrollViewer.Extent.Height > _rightScrollViewer.Viewport.Height)
        {
            _rightScrollViewer.Offset = new Vector(_rightScrollViewer.Offset.X, _rightScrollViewer.Extent.Height - _rightScrollViewer.Viewport.Height);
        }
    }
}

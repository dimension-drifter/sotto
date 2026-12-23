using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Sotto.Helpers;

namespace Sotto.Controls;

public sealed class SegmentedItem
{
    public required string Label { get; init; }
    public required string Value { get; init; }
    public FontFamily? FontFamily { get; init; }
}

public sealed class SegmentedControl : Control
{
    public static readonly DependencyProperty SelectedValueProperty =
        DependencyProperty.Register(nameof(SelectedValue), typeof(string), typeof(SegmentedControl),
            new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedChanged));

    private readonly List<SegmentedItem> _items = new();
    private readonly Grid _root = new();
    private readonly Border _track = new();
    private readonly Border _pill = new();
    private readonly Grid _row = new();
    private readonly TranslateTransform _pillShift = new();
    private readonly SpringAnimator _spring;
    private bool _ready;
    private double _slotWidth;

    public event EventHandler? SelectionChanged;

    public string SelectedValue
    {
        get => (string)GetValue(SelectedValueProperty);
        set => SetValue(SelectedValueProperty, value);
    }

    public SegmentedControl()
    {
        Focusable = false;
        _spring = new SpringAnimator(x => _pillShift.X = x, 480, 35);
        _track.CornerRadius = new CornerRadius(10);
        _track.Padding = new Thickness(3);
        _track.SetResourceReference(Border.BackgroundProperty, "Studio.SubtleFill");
        _track.SetResourceReference(Border.BorderBrushProperty, "Studio.Hairline");
        _track.BorderThickness = new Thickness(1);

        _pill.CornerRadius = new CornerRadius(8);
        _pill.HorizontalAlignment = HorizontalAlignment.Left;
        _pill.VerticalAlignment = VerticalAlignment.Stretch;
        _pill.Margin = new Thickness(3);
        _pill.IsHitTestVisible = false;
        _pill.RenderTransform = _pillShift;
        _pill.SetResourceReference(Border.BackgroundProperty, "Studio.Elevated");
        _pill.BorderThickness = new Thickness(1);
        _pill.SetResourceReference(Border.BorderBrushProperty, "Studio.HairlineStrong");

        _root.Children.Add(_track);
        _track.Child = new Grid { Children = { _pill, _row } };
        AddVisualChild(_root);
        AddLogicalChild(_root);
        Loaded += (_, _) =>
        {
            _ready = true;
            RefreshTheme();
            LayoutPill(false);
        };
        SizeChanged += (_, _) => LayoutPill(false);
    }

    public void RefreshTheme()
    {
        _track.SetResourceReference(Border.BackgroundProperty, "Studio.SubtleFill");
        _track.SetResourceReference(Border.BorderBrushProperty, "Studio.Hairline");
        _pill.SetResourceReference(Border.BackgroundProperty, "Studio.Elevated");
        _pill.SetResourceReference(Border.BorderBrushProperty, "Studio.HairlineStrong");
        Paint();
    }

    protected override int VisualChildrenCount => 1;
    protected override Visual GetVisualChild(int index) => _root;

    protected override Size MeasureOverride(Size constraint)
    {
        _root.Measure(constraint);
        return _root.DesiredSize;
    }

    protected override Size ArrangeOverride(Size arrangeBounds)
    {
        _root.Arrange(new Rect(arrangeBounds));
        LayoutPill(false);
        return arrangeBounds;
    }

    public void SetItems(IEnumerable<SegmentedItem> items)
    {
        _items.Clear();
        _items.AddRange(items);
        Rebuild();
    }

    private static void OnSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SegmentedControl control)
        {
            control.Paint();
            control.LayoutPill(true);
        }
    }

    private void Rebuild()
    {
        _row.Children.Clear();
        _row.ColumnDefinitions.Clear();
        for (int i = 0; i < _items.Count; i++)
        {
            _row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var item = _items[i];
            var button = new Button
            {
                Content = item.Label,
                Tag = item.Value,
                Focusable = true,
                Cursor = System.Windows.Input.Cursors.Hand,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(10, 5, 10, 5),
                FontSize = 12,
                FontWeight = FontWeights.Medium
            };
            if (TryFindResource("SegmentButton") is Style segmentStyle)
                button.Style = segmentStyle;
            if (item.FontFamily != null)
                button.FontFamily = item.FontFamily;
            button.SetResourceReference(ForegroundProperty, "Studio.InkSecondary");
            button.Click += (_, _) =>
            {
                if (SelectedValue == item.Value)
                    return;
                SelectedValue = item.Value;
                SelectionChanged?.Invoke(this, EventArgs.Empty);
            };
            Grid.SetColumn(button, i);
            _row.Children.Add(button);
        }
        Paint();
        LayoutPill(false);
    }

    private void Paint()
    {
        foreach (var child in _row.Children)
        {
            if (child is not Button button)
                continue;
            bool on = string.Equals(button.Tag as string, SelectedValue, StringComparison.Ordinal);
            button.SetResourceReference(ForegroundProperty, on ? "Studio.Ink" : "Studio.InkSecondary");
            button.FontWeight = on ? FontWeights.SemiBold : FontWeights.Medium;
        }
    }

    private void LayoutPill(bool animate)
    {
        if (_items.Count == 0 || _row.ActualWidth <= 0)
            return;
        int index = Math.Max(0, _items.FindIndex(i => i.Value == SelectedValue));
        double slot = _row.ActualWidth / _items.Count;
        if (Math.Abs(slot - _slotWidth) > 0.5 || _pill.Width <= 0)
        {
            _slotWidth = slot;
            _pill.Width = Math.Max(0, slot);
        }
        double target = Math.Round(index * slot);
        if (!_ready || !animate)
            _spring.Snap(target);
        else
            _spring.AnimateTo(target);
    }
}

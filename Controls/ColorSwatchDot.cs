using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Sotto.Controls;

public sealed class ColorSwatchDot : Button
{
    public static readonly DependencyProperty SwatchProperty =
        DependencyProperty.Register(nameof(Swatch), typeof(Brush), typeof(ColorSwatchDot),
            new PropertyMetadata(Brushes.White, OnSwatchChanged));

    public static readonly DependencyProperty IsSelectedProperty =
        DependencyProperty.Register(nameof(IsSelected), typeof(bool), typeof(ColorSwatchDot),
            new PropertyMetadata(false, OnSwatchChanged));

    private readonly Ellipse _dot = new() { Width = 20, Height = 20 };
    private readonly Ellipse _ring = new()
    {
        Width = 26,
        Height = 26,
        StrokeThickness = 1.5,
        Fill = Brushes.Transparent
    };

    public Brush Swatch
    {
        get => (Brush)GetValue(SwatchProperty);
        set => SetValue(SwatchProperty, value);
    }

    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    public ColorSwatchDot()
    {
        Width = 28;
        Height = 28;
        Padding = new Thickness(0);
        Background = Brushes.Transparent;
        BorderThickness = new Thickness(0);
        Cursor = System.Windows.Input.Cursors.Hand;
        var grid = new Grid();
        grid.Children.Add(_ring);
        grid.Children.Add(_dot);
        Content = grid;
        Paint();
    }

    private static void OnSwatchChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ColorSwatchDot dot)
            dot.Paint();
    }

    private void Paint()
    {
        _dot.Fill = Swatch;
        _ring.Stroke = IsSelected
            ? (TryFindResource("Accent.Tally") as Brush ?? Brushes.OrangeRed)
            : Brushes.Transparent;
    }
}

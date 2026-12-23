using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Sotto.Engine;

namespace Sotto.Overlay;

internal sealed class WaveformBars
{
    private readonly Rectangle[] _bars = new Rectangle[5];
    private readonly ScaleTransform[] _scales = new ScaleTransform[5];
    private readonly SpringChannel[] _channels = new SpringChannel[5];
    private readonly double[] _weights = [0.55, 0.82, 1.0, 0.78, 0.5];
    private readonly SpringEngine _engine;

    public WaveformBars(Panel host, SpringEngine engine, Brush fill)
    {
        _engine = engine;
        host.Children.Clear();
        for (int i = 0; i < 5; i++)
        {
            _scales[i] = new ScaleTransform(1, 0.18);
            _bars[i] = new Rectangle
            {
                Width = 3,
                Height = 14,
                RadiusX = 1.5,
                RadiusY = 1.5,
                Fill = fill,
                Margin = new Thickness(i == 0 ? 0 : 3, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = _scales[i]
            };
            host.Children.Add(_bars[i]);
            int index = i;
            _channels[i] = engine.AddHud(v => _scales[index].ScaleY = Math.Max(0.12, v), 0.18);
        }
    }

    public void SetFill(Brush fill)
    {
        foreach (var bar in _bars)
            bar.Fill = fill;
    }

    public void SetLevel(float level, bool live)
    {
        double energy = live ? Math.Clamp(level / 0.08, 0, 1) : 0.12;
        double breath = live ? 0 : 0.06 * Math.Sin(Environment.TickCount / 420.0);
        for (int i = 0; i < 5; i++)
        {
            double target = 0.16 + energy * _weights[i] * 0.84 + breath * _weights[i];
            _engine.SetTarget(_channels[i], Math.Clamp(target, 0.12, 1));
        }
    }
}

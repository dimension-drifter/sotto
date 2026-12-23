using System.Diagnostics;
using System.Windows;
using System.Windows.Media;

namespace Sotto.Engine;

internal sealed class SpringChannel
{
    public double Value;
    public double Velocity;
    public double Target;
    public double Stiffness;
    public double Damping;
    public double Mass;
    public Action<double>? Apply;

    public bool Settled =>
        Math.Abs(Velocity) < 0.01 && Math.Abs(Value - Target) < 0.01;

    public void Snap(double value)
    {
        Value = value;
        Target = value;
        Velocity = 0;
        Apply?.Invoke(Value);
    }

    public void SetTarget(double target) => Target = target;

    public void Step(double dt)
    {
        double accel = (-Stiffness * (Value - Target) - Damping * Velocity) / Mass;
        Velocity += accel * dt;
        Value += Velocity * dt;
        if (double.IsNaN(Value) || double.IsInfinity(Value) || double.IsNaN(Velocity) || double.IsInfinity(Velocity))
        {
            Snap(Target);
            return;
        }
        if (Settled)
        {
            Value = Target;
            Velocity = 0;
        }
    }
}

internal sealed class SpringEngine
{
    public const double HudStiffness = 340;
    public const double HudDamping = 27;
    public const double RailStiffness = 420;
    public const double RailDamping = 34;
    public const double PopoverStiffness = 440;
    public const double PopoverDamping = 32;
    public const double UiStiffness = 480;
    public const double UiDamping = 35;
    public const double Mass = 1;
    private const double Substep = 1.0 / 120.0;
    private const double MaxDt = 0.033;

    private readonly List<SpringChannel> _channels = new();
    private readonly Stopwatch _clock = new();
    private bool _hooked;
    private double _last;

    public SpringChannel Add(double stiffness, double damping, Action<double> apply, double initial = 0)
    {
        var channel = new SpringChannel
        {
            Value = initial,
            Target = initial,
            Stiffness = stiffness,
            Damping = damping,
            Mass = Mass,
            Apply = apply
        };
        _channels.Add(channel);
        apply(initial);
        return channel;
    }

    public SpringChannel AddHud(Action<double> apply, double initial = 0) =>
        Add(HudStiffness, HudDamping, apply, initial);

    public SpringChannel AddUi(Action<double> apply, double initial = 0) =>
        Add(UiStiffness, UiDamping, apply, initial);

    public void SetTarget(SpringChannel channel, double target, bool instant = false)
    {
        if (instant || !SystemParameters.ClientAreaAnimation)
        {
            channel.Snap(target);
            return;
        }

        channel.SetTarget(target);
        Hook();
    }

    public void SnapAll()
    {
        foreach (var channel in _channels)
            channel.Snap(channel.Target);
        Unhook();
    }

    public void Stop()
    {
        Unhook();
    }

    private void Hook()
    {
        if (_hooked)
            return;
        _hooked = true;
        _clock.Restart();
        _last = 0;
        CompositionTarget.Rendering += OnRender;
    }

    private void Unhook()
    {
        if (!_hooked)
            return;
        _hooked = false;
        CompositionTarget.Rendering -= OnRender;
        _clock.Reset();
    }

    private void OnRender(object? sender, EventArgs e)
    {
        double now = _clock.Elapsed.TotalSeconds;
        double dt = Math.Clamp(now - _last, 0, MaxDt);
        _last = now;
        if (dt <= 0)
            return;

        if (!SystemParameters.ClientAreaAnimation)
        {
            SnapAll();
            return;
        }

        double remaining = dt;
        while (remaining > 0)
        {
            double step = Math.Min(remaining, Substep);
            foreach (var channel in _channels)
            {
                if (!channel.Settled)
                    channel.Step(step);
            }
            remaining -= step;
        }

        bool any = false;
        foreach (var channel in _channels)
        {
            channel.Apply?.Invoke(channel.Value);
            if (!channel.Settled)
                any = true;
        }

        if (!any)
            Unhook();
    }
}

internal static class PressMotion
{
    public static void Bind(FrameworkElement element, SpringEngine engine)
    {
        var scale = new ScaleTransform(1, 1);
        element.RenderTransformOrigin = new Point(0.5, 0.5);
        element.RenderTransform = scale;
        var channel = engine.AddUi(v =>
        {
            scale.ScaleX = v;
            scale.ScaleY = v;
        }, 1);

        element.PreviewMouseLeftButtonDown += (_, _) => engine.SetTarget(channel, 0.97);
        element.PreviewMouseLeftButtonUp += (_, _) => engine.SetTarget(channel, 1);
        element.MouseLeave += (_, _) => engine.SetTarget(channel, 1);
    }
}

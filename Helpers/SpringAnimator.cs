using System.Diagnostics;
using System.Windows;
using System.Windows.Media;

namespace Sotto.Helpers;

internal sealed class Spring
{
    public double Value;
    public double Velocity;
    public double Target;
    public double Stiffness = 460;
    public double Damping = 34;
    public double Mass = 1;

    public void Snap(double value)
    {
        Value = value;
        Target = value;
        Velocity = 0;
    }

    public void Retarget(double target) => Target = target;

    public bool Step(double dt)
    {
        if (!SystemParameters.ClientAreaAnimation)
        {
            Snap(Target);
            return true;
        }

        dt = Math.Clamp(dt, 0, 0.033);
        if (dt <= 0)
            return false;

        double accel = (-Stiffness * (Value - Target) - Damping * Velocity) / Mass;
        Velocity += accel * dt;
        Value += Velocity * dt;
        if (double.IsNaN(Value) || double.IsInfinity(Value) || double.IsNaN(Velocity) || double.IsInfinity(Velocity))
        {
            Snap(Target);
            return true;
        }

        if (Math.Abs(Velocity) < 0.01 && Math.Abs(Value - Target) < 0.01)
        {
            Snap(Target);
            return true;
        }

        return false;
    }
}

internal sealed class SpringAnimator
{
    private readonly Spring _spring = new();
    private readonly Action<double> _apply;
    private readonly Stopwatch _clock = new();
    private bool _running;
    private double _last;

    public SpringAnimator(Action<double> apply, double stiffness, double damping, double mass = 1)
    {
        _apply = apply;
        _spring.Stiffness = stiffness;
        _spring.Damping = damping;
        _spring.Mass = mass;
    }

    public double Value => _spring.Value;

    public void Snap(double value)
    {
        Stop();
        _spring.Snap(value);
        _apply(value);
    }

    public void AnimateTo(double target)
    {
        if (!SystemParameters.ClientAreaAnimation)
        {
            Snap(target);
            return;
        }

        _spring.Retarget(target);
        if (_running)
            return;

        _running = true;
        _clock.Restart();
        _last = 0;
        CompositionTarget.Rendering += OnRender;
    }

    public void Stop()
    {
        if (!_running)
            return;
        _running = false;
        CompositionTarget.Rendering -= OnRender;
        _clock.Reset();
    }

    private void OnRender(object? sender, EventArgs e)
    {
        double now = _clock.Elapsed.TotalSeconds;
        double dt = now - _last;
        _last = now;
        bool settled = _spring.Step(dt);
        _apply(settled ? _spring.Target : _spring.Value);
        if (settled)
            Stop();
    }
}

internal static class Motion
{
    public static double EaseOutCubic(double t)
    {
        t = Math.Clamp(t, 0, 1);
        return 1 - Math.Pow(1 - t, 3);
    }
}

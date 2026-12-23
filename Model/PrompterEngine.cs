using System.Diagnostics;

namespace NotchPrompter.Model;

public enum PlaybackPhase
{
    Paused,
    Countdown,
    Running
}

public sealed class PrompterEngine
{
    public AppSettings Settings { get; }
    public PlaybackPhase Phase { get; private set; } = PlaybackPhase.Paused;
    public bool IsPlaying => Phase == PlaybackPhase.Running;
    public bool IsCountingDown => Phase == PlaybackPhase.Countdown;
    public bool IsVisible { get; private set; } = true;
    public bool AnimateNextVisibility { get; private set; } = true;
    public bool LastActionFromKeyboard { get; private set; }
    public double Offset { get; private set; }
    public double ContentHeight { get; set; }
    public float AudioLevel { get; private set; }
    public bool MicrophoneDenied { get; private set; }
    public double CountdownLeft { get; private set; }
    public string ActiveInputName { get; set; } = "the default microphone";
    public bool ShowSilenceHint { get; private set; }

    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private double? _lastTick;
    private bool _hovering;
    private double? _quietSince;

    public event Action? Changed;
    public event Action? LayoutChanged;

    public PrompterEngine(AppSettings settings)
    {
        Settings = settings;
        Settings.EnsureLibrary();
    }

    public void Notify() => Changed?.Invoke();
    public void NotifyLayout()
    {
        LayoutChanged?.Invoke();
        Changed?.Invoke();
    }

    public void Play(bool fromKeyboard = false)
    {
        if (Settings.VoiceActivation)
            return;
        LastActionFromKeyboard = fromKeyboard;
        if (Settings.CountdownSeconds > 0 && Offset < ContentHeight)
        {
            Phase = PlaybackPhase.Countdown;
            CountdownLeft = Settings.CountdownSeconds;
            _lastTick = null;
        }
        else
        {
            StartRunning();
        }
        Changed?.Invoke();
    }

    public void Pause(bool fromKeyboard = false)
    {
        LastActionFromKeyboard = fromKeyboard;
        Phase = PlaybackPhase.Paused;
        CountdownLeft = 0;
        Changed?.Invoke();
    }

    public void TogglePlay(bool fromKeyboard = false)
    {
        if (Settings.VoiceActivation)
            return;
        if (Phase is PlaybackPhase.Running or PlaybackPhase.Countdown)
            Pause(fromKeyboard);
        else
            Play(fromKeyboard);
    }

    public void Reset()
    {
        Phase = PlaybackPhase.Paused;
        Offset = 0;
        _lastTick = null;
        CountdownLeft = 0;
        Changed?.Invoke();
    }

    public void SetVisible(bool visible, bool animate = true)
    {
        AnimateNextVisibility = animate;
        LastActionFromKeyboard = !animate;
        IsVisible = visible;
        Changed?.Invoke();
    }

    public void ToggleVisible(bool animate = true) => SetVisible(!IsVisible, animate);

    public void SetScript(string text)
    {
        if (Settings.Script == text)
            return;
        Settings.Script = text;
        Offset = 0;
        _lastTick = null;
        Phase = PlaybackPhase.Paused;
        CountdownLeft = 0;
        NotifyLayout();
    }

    public void SelectScript(string id)
    {
        Settings.EnsureLibrary();
        if (Settings.Scripts.All(s => s.Id != id) || Settings.ActiveScriptId == id)
            return;
        Settings.ActiveScriptId = id;
        Offset = 0;
        _lastTick = null;
        Phase = PlaybackPhase.Paused;
        CountdownLeft = 0;
        NotifyLayout();
    }

    public void JumpTo(double offset)
    {
        Offset = Math.Max(0, offset);
        if (ContentHeight > 0)
            Offset = Math.Min(Offset, ContentHeight);
        _lastTick = null;
        Changed?.Invoke();
    }

    public void JumpSection(int delta, Func<int, double> offsetForIndex)
    {
        var sections = ScriptSections.Parse(Settings.Script);
        if (sections.Count == 0)
            return;

        int current = 0;
        for (int i = 0; i < sections.Count; i++)
        {
            if (offsetForIndex(sections[i].StartIndex) <= Offset + 0.5)
                current = i;
        }

        int next = Math.Clamp(current + delta, 0, sections.Count - 1);
        JumpTo(offsetForIndex(sections[next].StartIndex));
    }

    public void Tick()
    {
        double now = _clock.Elapsed.TotalSeconds;
        if (_lastTick == null)
        {
            _lastTick = now;
            if (Phase == PlaybackPhase.Countdown)
                Changed?.Invoke();
            return;
        }

        var dt = now - _lastTick.Value;
        _lastTick = now;
        if (dt <= 0)
            return;

        if (FrozenByHover())
        {
            Changed?.Invoke();
            return;
        }

        if (Phase == PlaybackPhase.Countdown)
        {
            CountdownLeft -= dt;
            if (CountdownLeft <= 0)
            {
                CountdownLeft = 0;
                StartRunning();
            }
            Changed?.Invoke();
            return;
        }

        if (Phase != PlaybackPhase.Running)
            return;

        Offset += Settings.Speed * dt;
        if (ContentHeight > 0 && Offset >= ContentHeight)
        {
            Offset = ContentHeight;
            Phase = PlaybackPhase.Paused;
        }
        Changed?.Invoke();
    }

    public void ScrollBack()
    {
        Offset = Math.Max(0, Offset - 20);
        Changed?.Invoke();
    }

    public void ScrollUp()
    {
        Offset = Math.Max(0, Offset - Settings.ManualScrollAmount);
        Changed?.Invoke();
    }

    public void ScrollDown()
    {
        Offset += Settings.ManualScrollAmount;
        Changed?.Invoke();
    }

    public void Nudge(double deltaPoints)
    {
        Offset = Math.Max(0, Offset - deltaPoints);
        Changed?.Invoke();
    }

    public void IncreaseSpeed()
    {
        Settings.Speed = Math.Min(100, Settings.Speed + Settings.SpeedIncrement);
        Changed?.Invoke();
    }

    public void DecreaseSpeed()
    {
        Settings.Speed = Math.Max(1, Settings.Speed - Settings.SpeedIncrement);
        Changed?.Invoke();
    }

    public void HoverEnter()
    {
        _hovering = true;
        Changed?.Invoke();
    }

    public void HoverLeave()
    {
        _hovering = false;
        _lastTick = null;
        Changed?.Invoke();
    }

    private bool FrozenByHover() =>
        Settings.PauseOnHover && _hovering && !Settings.VoiceActivation;

    public bool IsHovering => _hovering;

    public void ApplyVoiceLevel(float rms)
    {
        AudioLevel = 0.5f * AudioLevel + 0.5f * rms;
        if (!Settings.VoiceActivation)
        {
            ShowSilenceHint = false;
            _quietSince = null;
            Changed?.Invoke();
            return;
        }

        double now = _clock.Elapsed.TotalSeconds;
        if (AudioLevel > Settings.AudioThreshold)
        {
            _lastTick = null;
            Phase = PlaybackPhase.Running;
            _quietSince = null;
            ShowSilenceHint = false;
        }
        else
        {
            Phase = PlaybackPhase.Paused;
            _quietSince ??= now;
            ShowSilenceHint = now - _quietSince.Value >= 4;
        }
        Changed?.Invoke();
    }

    public void SetVoiceActivation(bool enabled, bool microphoneOk)
    {
        MicrophoneDenied = enabled && !microphoneOk;
        Settings.VoiceActivation = enabled && microphoneOk;
        if (!Settings.VoiceActivation)
        {
            AudioLevel = 0;
            ShowSilenceHint = false;
            _quietSince = null;
            if (enabled && !microphoneOk)
                Phase = PlaybackPhase.Paused;
        }
        Changed?.Invoke();
    }

    public void ClearMicrophoneDenied()
    {
        MicrophoneDenied = false;
        Changed?.Invoke();
    }

    public void ReportNoMicrophone()
    {
        ActiveInputName = "";
        AudioLevel = 0;
        Phase = PlaybackPhase.Paused;
        ShowSilenceHint = Settings.VoiceActivation;
        Changed?.Invoke();
    }

    private void StartRunning()
    {
        Phase = PlaybackPhase.Running;
        CountdownLeft = 0;
        _lastTick = null;
    }
}

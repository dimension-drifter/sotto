using System.Diagnostics;
using Sotto.Native;

namespace Sotto.Model;

public enum PlaybackPhase
{
    Paused,
    Countdown,
    Running,
    Holding
}

public sealed class PrompterEngine
{
    private const double VoiceHangoverSeconds = 0.35;
    private const double VoiceRampUpTau = 0.10;
    private const double VoiceRampDownTau = 0.16;

    public AppSettings Settings { get; }
    public PlaybackPhase Phase { get; private set; } = PlaybackPhase.Paused;
    public bool IsPlaying => Phase == PlaybackPhase.Running;
    public bool IsCountingDown => Phase == PlaybackPhase.Countdown;
    public bool IsHolding => Phase == PlaybackPhase.Holding;
    public double HoldLeft { get; private set; }
    public int BeatIndex { get; private set; }
    public string ClipboardNotice { get; private set; } = "";

    public void ClearClipboardNotice()
    {
        if (ClipboardNotice.Length == 0)
            return;
        ClipboardNotice = "";
        Changed?.Invoke();
    }
    public bool IsOverlayVisible { get; private set; } = true;
    public bool IsVisible => IsOverlayVisible;
    public bool AnimateNextVisibility { get; private set; } = true;
    public bool IsListening => Settings.VoiceActivation && _voiceSession && !IsCountingDown;
    public bool LastActionFromKeyboard { get; private set; }
    public double Offset { get; private set; }
    public double ContentHeight { get; set; }
    public float AudioLevel { get; private set; }
    public CaptureFailure? MicrophoneError { get; private set; }
    public double CountdownLeft { get; private set; }
    public string ActiveInputName { get; set; } = "the default microphone";
    public bool ShowSilenceHint { get; private set; }
    public bool IsVoiceSpeaking { get; private set; }
    public double VoiceScrollFactor => _voiceSpeedFactor;
    public bool IsVoiceCoasting => Settings.VoiceActivation && (_voiceSpeedFactor > 0.002 || IsVoiceSpeaking);

    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private double? _lastTick;
    private bool _hovering;
    private double? _quietSince;
    private double _lastSpeechTime = double.NegativeInfinity;
    private double _voiceSpeedFactor;
    private double _holdSpeed = 1;
    private int _nextPause;
    private List<PauseCue> _pauses = new();
    private double _clipboardUntil;
    private bool _voiceSession;
    private bool _beatReady;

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
        LastActionFromKeyboard = fromKeyboard;
        EnsureOverlayVisible();
        if (Settings.BeatMode && !Settings.VoiceActivation)
        {
            if (WantsCountdown())
                BeginCountdown();
            Changed?.Invoke();
            return;
        }

        if (WantsCountdown() && (Settings.VoiceActivation || Offset < ContentHeight))
        {
            BeginCountdown();
            Changed?.Invoke();
            return;
        }

        FinishCountdown();
        Changed?.Invoke();
    }

    public void Pause(bool fromKeyboard = false)
    {
        LastActionFromKeyboard = fromKeyboard;
        Phase = PlaybackPhase.Paused;
        CountdownLeft = 0;
        HoldLeft = 0;
        _holdSpeed = 1;
        _voiceSession = false;
        _beatReady = false;
        Changed?.Invoke();
    }

    public void CancelCountdown(bool fromKeyboard = false)
    {
        if (Phase != PlaybackPhase.Countdown)
            return;
        Pause(fromKeyboard);
    }

    public void TogglePlay(bool fromKeyboard = false)
    {
        EnsureOverlayVisible();
        if (Phase == PlaybackPhase.Countdown)
        {
            CancelCountdown(fromKeyboard);
            return;
        }
        if (Settings.BeatMode && !Settings.VoiceActivation)
        {
            if (!_beatReady)
            {
                Play(fromKeyboard);
                return;
            }
            AdvanceBeat(1);
            return;
        }
        if (Phase == PlaybackPhase.Holding)
        {
            EndHold();
            return;
        }
        if (Phase == PlaybackPhase.Running || _voiceSession)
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
        HoldLeft = 0;
        BeatIndex = 0;
        _nextPause = 0;
        _holdSpeed = 1;
        _voiceSpeedFactor = 0;
        _voiceSession = false;
        _beatReady = false;
        IsVoiceSpeaking = false;
        Changed?.Invoke();
    }

    public void SetOverlayVisible(bool visible, bool animate = true)
    {
        AnimateNextVisibility = animate;
        LastActionFromKeyboard = !animate;
        if (!visible)
        {
            Phase = PlaybackPhase.Paused;
            CountdownLeft = 0;
            HoldLeft = 0;
            _holdSpeed = 1;
            _voiceSession = false;
            _beatReady = false;
        }
        IsOverlayVisible = visible;
        Changed?.Invoke();
    }

    public void SetVisible(bool visible, bool animate = true) => SetOverlayVisible(visible, animate);

    public void ToggleVisible(bool animate = true) => SetOverlayVisible(!IsOverlayVisible, animate);

    public void EnsureOverlayVisible()
    {
        if (IsOverlayVisible)
            return;
        SetOverlayVisible(true, animate: true);
    }

    public void SetScript(string text)
    {
        if (Settings.Script == text)
            return;
        Settings.Script = text;
        Offset = 0;
        _lastTick = null;
        Phase = PlaybackPhase.Paused;
        CountdownLeft = 0;
        HoldLeft = 0;
        BeatIndex = 0;
        _nextPause = 0;
        _voiceSpeedFactor = 0;
        NotifyLayout();
    }

    public void SelectScript(string id)
    {
        Settings.EnsureLibrary();
        if (Settings.Scripts.All(s => s.Id != id))
            return;
        if (Settings.ActiveScriptId == id && !Settings.UsingQuickScratchpad)
            return;
        Settings.UsingQuickScratchpad = false;
        Settings.ActiveScriptId = id;
        Offset = 0;
        _lastTick = null;
        Phase = PlaybackPhase.Paused;
        CountdownLeft = 0;
        HoldLeft = 0;
        BeatIndex = 0;
        _nextPause = 0;
        _voiceSpeedFactor = 0;
        NotifyLayout();
    }

    public void LoadQuickScratchpad(string text)
    {
        Settings.UsingQuickScratchpad = true;
        Settings.QuickScratchpadBody = AppSettings.NormalizeNewlines(text);
        Offset = 0;
        _lastTick = null;
        Phase = PlaybackPhase.Paused;
        CountdownLeft = 0;
        HoldLeft = 0;
        BeatIndex = 0;
        _nextPause = 0;
        _voiceSpeedFactor = 0;
        ClipboardNotice = "Loaded from clipboard";
        _clipboardUntil = _clock.Elapsed.TotalSeconds + 1.5;
        if (!IsOverlayVisible)
            SetOverlayVisible(true, animate: true);
        NotifyLayout();
    }

    public void AdvanceBeat(int delta)
    {
        var beats = ScriptBeats.Parse(Settings.Script);
        if (beats.Count == 0)
            return;
        BeatIndex = Math.Clamp(BeatIndex + delta, 0, beats.Count - 1);
        Changed?.Invoke();
    }

    public void EndHold()
    {
        if (Phase != PlaybackPhase.Holding)
            return;
        HoldLeft = 0;
        _holdSpeed = 1;
        Phase = PlaybackPhase.Running;
        _lastTick = null;
        Changed?.Invoke();
    }

    public void RefreshPauses(Func<int, double> offsetForIndex)
    {
        _pauses = PauseCues.Parse(Settings.Script);
        _nextPause = 0;
        while (_nextPause < _pauses.Count && offsetForIndex(_pauses[_nextPause].StartIndex) <= Offset + 0.5)
            _nextPause++;
    }

    public void JumpTo(double offset)
    {
        Offset = Math.Max(0, offset);
        if (ContentHeight > 0)
            Offset = Math.Min(Offset, ContentHeight);
        _lastTick = null;
        if (_pauseOffset != null)
            RefreshPauses(_pauseOffset);
        Changed?.Invoke();
    }

    public void JumpSection(int delta, Func<int, double> offsetForIndex)
    {
        if (Settings.BeatMode)
        {
            AdvanceBeat(delta);
            return;
        }
        var sections = ScriptSections.Parse(Settings.Script);
        if (sections.Count == 0)
            return;

        int current = ScriptSections.CurrentIndex(sections, offsetForIndex, Offset);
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

        double dt = Math.Min(now - _lastTick.Value, 0.1);
        _lastTick = now;
        if (dt <= 0)
            return;

        if (FrozenByHover() && Phase != PlaybackPhase.Countdown)
        {
            Changed?.Invoke();
            return;
        }

        if (_clipboardUntil > 0 && now >= _clipboardUntil)
        {
            _clipboardUntil = 0;
            ClipboardNotice = "";
        }

        if (Phase == PlaybackPhase.Countdown)
        {
            CountdownLeft -= dt;
            if (CountdownLeft <= 0)
            {
                CountdownLeft = 0;
                FinishCountdown();
            }
            Changed?.Invoke();
            return;
        }

        if (Phase == PlaybackPhase.Holding)
        {
            HoldLeft -= dt;
            if (HoldLeft <= 0)
            {
                HoldLeft = 0;
                _holdSpeed = 1;
                Phase = PlaybackPhase.Running;
            }
            Changed?.Invoke();
            return;
        }

        if (Settings.VoiceActivation)
        {
            if (!_voiceSession)
            {
                Changed?.Invoke();
                return;
            }
            double target = IsVoiceSpeaking ? 1.0 : 0.0;
            double tau = target > _voiceSpeedFactor ? VoiceRampUpTau : VoiceRampDownTau;
            double alpha = 1.0 - Math.Exp(-dt / tau);
            _voiceSpeedFactor += (target - _voiceSpeedFactor) * alpha;

            if (_voiceSpeedFactor < 0.01 && !IsVoiceSpeaking)
            {
                _voiceSpeedFactor = 0;
                if (Phase == PlaybackPhase.Running)
                    Phase = PlaybackPhase.Paused;
                Changed?.Invoke();
                return;
            }

            Offset += Settings.Speed * _voiceSpeedFactor * dt;
            if (TryBeginHold())
            {
                Changed?.Invoke();
                return;
            }
            if (ContentHeight > 0 && Offset >= ContentHeight)
            {
                Offset = ContentHeight;
                _voiceSpeedFactor = 0;
                Phase = PlaybackPhase.Paused;
            }
            Changed?.Invoke();
            return;
        }

        if (Settings.BeatMode)
            return;

        if (Phase != PlaybackPhase.Running)
            return;

        ApproachPause();
        Offset += Settings.Speed * _holdSpeed * dt;
        if (TryBeginHold())
        {
            Changed?.Invoke();
            return;
        }
        if (ContentHeight > 0 && Offset >= ContentHeight)
        {
            Offset = ContentHeight;
            Phase = PlaybackPhase.Paused;
            _holdSpeed = 1;
        }
        Changed?.Invoke();
    }

    private void ApproachPause()
    {
        _holdSpeed = 1;
        if (!Settings.HonorPauseCues || _nextPause >= _pauses.Count)
            return;
        double mark = OverlayPauseOffset(_pauses[_nextPause].StartIndex);
        double remain = mark - Offset;
        if (remain <= 0 || remain > 36)
            return;
        _holdSpeed = Math.Max(0.12, remain / 36.0);
    }

    private bool TryBeginHold()
    {
        if (!Settings.HonorPauseCues || _nextPause >= _pauses.Count)
            return false;
        var cue = _pauses[_nextPause];
        double mark = OverlayPauseOffset(cue.StartIndex);
        if (Offset + 0.5 < mark)
            return false;
        Offset = mark;
        HoldLeft = cue.Seconds;
        Phase = PlaybackPhase.Holding;
        _holdSpeed = 1;
        _nextPause++;
        return true;
    }

    private Func<int, double>? _pauseOffset;

    public void BindPauseOffsets(Func<int, double> offsetForIndex) => _pauseOffset = offsetForIndex;

    private double OverlayPauseOffset(int startIndex) =>
        _pauseOffset?.Invoke(startIndex) ?? 0;

    public void ScrollBack()
    {
        if (Settings.BeatMode)
        {
            AdvanceBeat(-1);
            return;
        }
        if (IsHolding)
        {
            EndHold();
            return;
        }
        Offset = Math.Max(0, Offset - 20);
        Changed?.Invoke();
    }

    public void ScrollUp()
    {
        if (Settings.BeatMode)
        {
            AdvanceBeat(-1);
            return;
        }
        if (IsHolding)
        {
            EndHold();
            return;
        }
        Offset = Math.Max(0, Offset - Settings.ManualScrollAmount);
        Changed?.Invoke();
    }

    public void ScrollDown()
    {
        if (Settings.BeatMode)
        {
            AdvanceBeat(1);
            return;
        }
        if (IsHolding)
        {
            EndHold();
            return;
        }
        Offset += Settings.ManualScrollAmount;
        if (ContentHeight > 0)
            Offset = Math.Min(Offset, ContentHeight);
        Changed?.Invoke();
    }

    public void Nudge(double deltaPoints)
    {
        if (Settings.BeatMode)
        {
            AdvanceBeat(deltaPoints > 0 ? -1 : 1);
            return;
        }
        if (IsHolding)
        {
            EndHold();
            return;
        }
        Offset = Math.Max(0, Offset - deltaPoints);
        if (ContentHeight > 0)
            Offset = Math.Min(Offset, ContentHeight);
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
        float blend = rms > AudioLevel ? 0.65f : 0.22f;
        AudioLevel = AudioLevel + (rms - AudioLevel) * blend;

        if (!Settings.VoiceActivation)
        {
            IsVoiceSpeaking = false;
            _voiceSpeedFactor = 0;
            ShowSilenceHint = false;
            _quietSince = null;
            Changed?.Invoke();
            return;
        }

        if (!_voiceSession || IsCountingDown || !IsOverlayVisible)
        {
            IsVoiceSpeaking = false;
            Changed?.Invoke();
            return;
        }

        double now = _clock.Elapsed.TotalSeconds;
        double threshold = Math.Max(0.0005, Settings.AudioThreshold);
        double sustainThreshold = threshold * 0.7;

        bool heardNow = IsVoiceSpeaking
            ? AudioLevel > sustainThreshold
            : AudioLevel > threshold;

        if (heardNow)
        {
            _lastSpeechTime = now;
            _quietSince = null;
            ShowSilenceHint = false;
        }

        bool speaking = heardNow || (now - _lastSpeechTime <= VoiceHangoverSeconds);
        bool wasActive = Phase == PlaybackPhase.Running || _voiceSpeedFactor > 0.002;
        IsVoiceSpeaking = speaking;

        if (speaking)
        {
            if (ContentHeight <= 0 || Offset < ContentHeight)
            {
                if (!wasActive)
                    _lastTick = null;
                Phase = PlaybackPhase.Running;
            }
        }
        else
        {
            _quietSince ??= now;
            ShowSilenceHint = now - _quietSince.Value >= 4;
            if (_voiceSpeedFactor <= 0.002)
                Phase = PlaybackPhase.Paused;
        }

        Changed?.Invoke();
    }

    public void SetVoiceActivation(bool enabled, bool microphoneOk, CaptureFailure? failure = null)
    {
        MicrophoneError = enabled && !microphoneOk ? failure : null;
        Settings.VoiceActivation = enabled && microphoneOk;
        if (!Settings.VoiceActivation)
        {
            AudioLevel = 0;
            IsVoiceSpeaking = false;
            _voiceSpeedFactor = 0;
            _voiceSession = false;
            _lastSpeechTime = double.NegativeInfinity;
            ShowSilenceHint = false;
            _quietSince = null;
            if (enabled && !microphoneOk)
                Phase = PlaybackPhase.Paused;
        }
        Changed?.Invoke();
    }

    public void ClearMicrophoneError()
    {
        MicrophoneError = null;
        Changed?.Invoke();
    }

    public void ReportNoMicrophone()
    {
        ActiveInputName = "";
        AudioLevel = 0;
        IsVoiceSpeaking = false;
        _voiceSpeedFactor = 0;
        Phase = PlaybackPhase.Paused;
        ShowSilenceHint = Settings.VoiceActivation;
        Changed?.Invoke();
    }

    private bool WantsCountdown() =>
        Settings.CountdownEnabled && Settings.CountdownSeconds > 0;

    private void BeginCountdown()
    {
        Phase = PlaybackPhase.Countdown;
        CountdownLeft = Settings.CountdownSeconds;
        _voiceSession = false;
        _lastTick = null;
    }

    private void FinishCountdown()
    {
        CountdownLeft = 0;
        HoldLeft = 0;
        _holdSpeed = 1;
        _lastTick = null;
        if (Settings.VoiceActivation)
        {
            _voiceSession = true;
            Phase = PlaybackPhase.Paused;
            return;
        }

        _voiceSession = false;
        if (Settings.BeatMode)
        {
            _beatReady = true;
            Phase = PlaybackPhase.Paused;
            return;
        }

        StartRunning();
    }

    private void StartRunning()
    {
        Phase = PlaybackPhase.Running;
        CountdownLeft = 0;
        HoldLeft = 0;
        _holdSpeed = 1;
        _lastTick = null;
    }

    public double EstimatedSeconds()
    {
        double scroll = Settings.Speed <= 0 ? 0 : Math.Max(0, ContentHeight) / Settings.Speed;
        double pauses = Settings.HonorPauseCues ? PauseCues.TotalSeconds(Settings.Script) : 0;
        return scroll + pauses;
    }

    public void AutoFitSpeed(double targetSeconds)
    {
        double pauses = Settings.HonorPauseCues ? PauseCues.TotalSeconds(Settings.Script) : 0;
        double available = Math.Max(1, targetSeconds - pauses);
        double height = Math.Max(1, ContentHeight);
        Settings.Speed = Math.Clamp(height / available, 1, 100);
        Changed?.Invoke();
    }
}

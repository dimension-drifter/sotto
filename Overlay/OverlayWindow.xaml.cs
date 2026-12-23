using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using Sotto.Engine;
using Sotto.Helpers;
using Sotto.Model;
using Sotto.Native;
using Sotto.Settings;

namespace Sotto.Overlay;

public partial class OverlayWindow : Window
{
    private readonly PrompterEngine _engine;
    private readonly Action _openSettings;
    private readonly Action _onLayoutSaved;
    private HwndSource? _source;
    private IntPtr _hwnd;
    private bool _placed;
    private readonly DispatcherTimer _animTimer = new() { Interval = TimeSpan.FromMilliseconds(15) };
    private int _animFromX, _animFromY, _animFromW, _animFromH;
    private int _animToX, _animToY, _animToW, _animToH;
    private bool _hideAfterAnim;
    private bool _layoutQueued;
    private bool _hoverShown;
    private bool _rendering;
    private readonly Stopwatch _animClock = new();
    private bool _dragging;
    private bool _resizing;
    private int _dragStartX, _dragStartY, _dragOriginX, _dragOriginY, _dragOriginW, _dragOriginH;
    private string _resizeEdge = "";
    private bool _sectionsOpen;
    private double _cueExtra;
    private double _hoverExtra;
    private bool _stayOnTop = true;
    private CaptureStatus _captureStatus;
    private string _lastTheme = "";
    private bool _wasBusy;
    private bool _eyelineBusy;
    private bool _wasCountingDown;
    private int _lastCountdownDigit = -1;
    private string _lastGlyphKey = "";
    private Brush? _progressBusyBrush;
    private SolidColorBrush? _progressIdleBrush;
    private SolidColorBrush? _eyelineAccentBrush;
    private SolidColorBrush? _eyelineVoiceBrush;
    private readonly SpringAnimator _hoverFade;
    private readonly SpringEngine _springs = new();
    private WaveformBars? _wave;
    private readonly DispatcherTimer _scrollReveal = new() { Interval = TimeSpan.FromMilliseconds(900) };
    private readonly DispatcherTimer _breathTimer = new() { Interval = TimeSpan.FromMilliseconds(50) };
    private bool _scrollVisible;
    private bool _wasArmed;

    private static readonly Geometry MicGlyphGeometry = Geometry.Parse("M7.5,2.2 C6.4,2.2 5.6,3 5.6,4.1 L5.6,7.2 C5.6,8.3 6.4,9.1 7.5,9.1 C8.6,9.1 9.4,8.3 9.4,7.2 L9.4,4.1 C9.4,3 8.6,2.2 7.5,2.2 Z M4.2,7.4 C4.2,9.3 5.6,10.7 7.5,10.7 C9.4,10.7 10.8,9.3 10.8,7.4 L12,7.4 C12,9.8 10.2,11.7 8,12 L8,13.4 L7,13.4 L7,12 C4.8,11.7 3,9.8 3,7.4 Z");
    private static readonly Geometry PauseGlyphGeometry = Geometry.Parse("M4.2,3 L6.2,3 L6.2,12 L4.2,12 Z M8.8,3 L10.8,3 L10.8,12 L8.8,12 Z");
    private static readonly Geometry PlayGlyphGeometry = Geometry.Parse("M4.6,2.6 L4.6,12.4 L12.4,7.5 Z");

    public OverlayWindow(PrompterEngine engine, Action openSettings, Action onLayoutSaved)
    {
        _engine = engine;
        _openSettings = openSettings;
        _onLayoutSaved = onLayoutSaved;
        InitializeComponent();
        _hoverFade = new SpringAnimator(v =>
        {
            HoverBar.Opacity = v;
            HoverScale.ScaleX = 0.96 + 0.04 * v;
            HoverScale.ScaleY = 0.96 + 0.04 * v;
            HoverShift.Y = 6 * (1 - v);
        }, 340, 27);
        _wave = new WaveformBars(WaveHost, _springs, new SolidColorBrush(Color.FromRgb(247, 246, 242)));
        _scrollReveal.Tick += (_, _) =>
        {
            _scrollReveal.Stop();
            if (!_engine.IsHovering)
                FadeScrollbar(false);
        };
        _breathTimer.Tick += (_, _) =>
        {
            if (_engine.IsVisible && !_engine.IsPlaying)
                _wave?.SetLevel(_engine.AudioLevel, false);
        };
        _breathTimer.Start();

        _engine.Changed += OnEngineChanged;
        _engine.LayoutChanged += QueueLayout;
        Loaded += (_, _) =>
        {
            ApplyLayout();
            Place(false);
            if (_engine.IsVisible)
                Slide(true, SystemParameters.ClientAreaAnimation);
        };

        _animTimer.Tick += OnAnimTick;
        MouseEnter += (_, _) => _engine.HoverEnter();
        MouseLeave += (_, _) =>
        {
            if (!_dragging && !_resizing)
                _engine.HoverLeave();
        };
        MouseWheel += OnWheel;
        MouseLeftButtonDown += OnDragStart;
        MouseMove += OnDragMove;
        MouseLeftButtonUp += OnDragEnd;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _hwnd = new WindowInteropHelper(this).Handle;
        _source = HwndSource.FromHwnd(_hwnd);
        _source?.AddHook(WndProc);
        Win32.ApplyOverlayStyles(_hwnd);
        ApplyCaptureAffinity();
    }

    internal CaptureStatus LastCapture => _captureStatus;

    internal IntPtr Handle => _hwnd;

    internal void CycleCaptureAffinity()
    {
        CaptureAffinity.Cycle(_hwnd, _engine.Settings.HideFromScreenRecording);
        ApplyCaptureAffinity();
    }

    public void SetStayOnTop(bool stayOnTop)
    {
        _stayOnTop = stayOnTop;
        Topmost = stayOnTop;
        if (_hwnd == IntPtr.Zero)
            return;
        Win32.SetWindowPos(
            _hwnd,
            new IntPtr(stayOnTop ? Win32.HwndTopmost : Win32.HwndNotopmost),
            0, 0, 0, 0,
            Win32.SwpNomove | Win32.SwpNosize | Win32.SwpNoactivate);
    }

    public void RefreshFromSettings()
    {
        ApplyLayout();
        Place(true);
        ApplyCaptureAffinity();
    }

    public void ApplyVisibility(bool animate = true)
    {
        bool shouldAnimate = animate && SystemParameters.ClientAreaAnimation;
        Slide(_engine.IsVisible, shouldAnimate);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == Win32.WmMouseactivate)
        {
            handled = true;
            return new IntPtr(Win32.MaNoactivate);
        }
        if (msg == Win32.WmDisplaychange || msg == Win32.WmDpichanged)
            Dispatcher.BeginInvoke(() =>
            {
                Place(false);
                CycleCaptureAffinity();
            });
        return IntPtr.Zero;
    }

    private void OnEngineChanged()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(OnEngineChanged);
            return;
        }

        ScrollShift.Y = -_engine.Offset;
        bool armed = IsArmedIdle();
        if (armed != _wasArmed)
        {
            ApplyLayout();
            return;
        }
        ReadRow.Height = new GridLength(armed ? 28 : Math.Max(40, _engine.Settings.Height));
        Width = OverlayWidthDip();
        Height = OverlayHeightDip();
        UpdateProgress();
        UpdatePlayGlyph();
        UpdateHoverSpeed();
        UpdateHoverBar();
        UpdateCountdown();
        UpdateSilenceHint();
        UpdateVoiceCue();
        UpdateRenderLoop();
        UpdateEyeline();
        UpdateSectionHighlight();
        ApplyHudState();
        ShapeWindow();
    }

    private void QueueLayout()
    {
        if (_layoutQueued)
            return;
        _layoutQueued = true;
        Dispatcher.BeginInvoke(() =>
        {
            _layoutQueued = false;
            ApplyLayout();
            Place(true);
            ApplyCaptureAffinity();
        });
    }

    private void ApplyLayout()
    {
        bool light = _engine.Settings.Theme == "light";
        bool themeChanged = _lastTheme.Length > 0 && _lastTheme != _engine.Settings.Theme;
        _lastTheme = _engine.Settings.Theme;

        var palette = light ? ThemePalette.Light : ThemePalette.Dark;
        var background = Color.FromArgb(235, 12, 12, 14);
        var text = ScriptLayout.ResolveTextColor(_engine.Settings);
        var surface = new SolidColorBrush(background);
        Root.Background = surface;
        Background = new SolidColorBrush(Color.FromRgb(12, 12, 14));
        FloatFrame.Visibility = _engine.Settings.Floating ? Visibility.Visible : Visibility.Collapsed;
        FloatFrame.BorderBrush = new SolidColorBrush(Color.FromArgb(31, 255, 255, 255));
        InnerHairline.BorderBrush = new SolidColorBrush(Color.FromArgb(31, 255, 255, 255));
        ApplyHoverChrome(palette, light);
        ApplyFocalMask();

        ReadRow.Height = new GridLength(IsArmedIdle() ? 28 : Math.Max(40, _engine.Settings.Height));
        Width = OverlayWidthDip();
        if (_sectionsOpen)
        {
            CueHost.Visibility = Visibility.Visible;
            _cueExtra = MeasureCueExtra();
        }
        Height = OverlayHeightDip();
        StatusStrip.Visibility = Visibility.Visible;
        ApplyHudState();
        _wasArmed = IsArmedIdle();
        bool hoverChrome = _engine.Settings.ShowHoverControls;
        if (!hoverChrome)
            _hoverShown = false;
        HoverHost.Visibility = _hoverShown && hoverChrome ? Visibility.Visible : Visibility.Collapsed;
        HoverHost.Background = surface;
        StatusStrip.Visibility = _hoverShown && hoverChrome ? Visibility.Collapsed : Visibility.Visible;
        LipRow.Height = new GridLength(_hoverShown && hoverChrome ? 40 : (HasMicWarning() ? 24 : 0));
        _hoverExtra = 0;
        Height = OverlayHeightDip();
        CueHost.Background = surface;
        ScriptBlock.Width = Math.Max(40, OverlayWidthDip());
        ScriptLayout.Fill(ScriptBlock, _engine.Settings, new SolidColorBrush(text));
        ScriptBlock.Measure(new Size(ScriptBlock.Width, double.PositiveInfinity));
        _engine.ContentHeight = Math.Max(1, ScriptBlock.DesiredSize.Height);

        double readHeight = Math.Max(40, _engine.Settings.Height);
        ApplyFade(TopFade, _engine.Settings.EnableTopFade, Math.Max(12, readHeight * 0.18), Color.FromRgb(12, 12, 14), true);
        ApplyFade(BottomFade, _engine.Settings.EnableBottomFade, Math.Max(16, readHeight * 0.28), Color.FromRgb(12, 12, 14), false);
        CueCountLabel.Foreground = new SolidColorBrush(Color.FromArgb(107, 247, 246, 242));
        if (themeChanged)
            AnimateRestyle();

        ProgressTrack.Background = new SolidColorBrush(Color.FromArgb(31, 255, 255, 255));
        ProgressTrack.Visibility = _engine.Settings.ShowProgressBar ? Visibility.Visible : Visibility.Collapsed;
        _progressBusyBrush = new SolidColorBrush(Color.FromRgb(217, 72, 91));
        _progressIdleBrush = new SolidColorBrush(Color.FromArgb(31, 255, 255, 255));
        _eyelineAccentBrush = new SolidColorBrush(Color.FromRgb(247, 246, 242));
        _eyelineVoiceBrush = new SolidColorBrush(Color.FromRgb(217, 72, 91));
        _lastGlyphKey = "";
        EyelineTick.Fill = _eyelineAccentBrush;
        TallyRule.Fill = new SolidColorBrush(Color.FromRgb(217, 72, 91));
        CountdownRing.BorderBrush = new SolidColorBrush(Color.FromRgb(217, 72, 91));
        CountdownLabel.Foreground = new SolidColorBrush(Color.FromRgb(247, 246, 242));
        CountdownPill.Background = new SolidColorBrush(Color.FromArgb(242, 12, 12, 14));
        CountdownPill.BorderBrush = new SolidColorBrush(Color.FromArgb(31, 255, 255, 255));
        StatusStrip.Background = Brushes.Transparent;
        StatusText.Foreground = new SolidColorBrush(Color.FromArgb(107, 247, 246, 242));
        WarningLip.Background = surface;
        WarningDot.Fill = new SolidColorBrush(Color.FromRgb(229, 169, 60));
        WarningText.Foreground = new SolidColorBrush(Color.FromRgb(247, 246, 242));
        SilenceDot.Fill = new SolidColorBrush(Color.FromRgb(229, 169, 60));
        SilenceHint.Background = new SolidColorBrush(Color.FromArgb(242, 12, 12, 14));
        SilenceHint.BorderBrush = new SolidColorBrush(Color.FromArgb(31, 255, 255, 255));
        SilenceText.Foreground = new SolidColorBrush(Color.FromArgb(107, 247, 246, 242));
        SectionPanel.Background = new SolidColorBrush(Color.FromArgb(242, 12, 12, 14));
        SectionPanel.BorderBrush = new SolidColorBrush(Color.FromArgb(31, 255, 255, 255));
        CueHost.Background = surface;
        CueHost.BorderBrush = new SolidColorBrush(Color.FromArgb(31, 255, 255, 255));
        HoverHost.Background = surface;
        ApplyOverlayTips();

        ScrollShift.Y = -_engine.Offset;
        UpdateProgress();
        UpdatePlayGlyph();
        UpdateHoverSpeed();
        UpdateHoverBar();
        UpdateCountdown();
        UpdateSilenceHint();
        UpdateVoiceCue();
        UpdateSectionButton();
        UpdateEyeline();
        UpdateSectionHighlight();
        Cursor = _engine.Settings.Floating ? Cursors.SizeAll : Cursors.Arrow;
        if (_hwnd != IntPtr.Zero && _engine.IsVisible)
            Place(false);
        else
            ShapeWindow();
    }

    private static void ApplyFade(Rectangle fade, bool enabled, double height, Color color, bool top)
    {
        fade.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
        fade.Height = height;
        var brush = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
        // Smooth 8-stop eased alpha curve eliminates visible gradient seams on the reading edge.
        double[] stops = [0.0, 0.14, 0.28, 0.44, 0.60, 0.76, 0.90, 1.0];
        byte[] topAlphas = [255, 236, 198, 146, 92, 44, 12, 0];
        for (int i = 0; i < stops.Length; i++)
        {
            byte alpha = top ? topAlphas[i] : topAlphas[stops.Length - 1 - i];
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(alpha, color.R, color.G, color.B), stops[i]));
        }
        fade.Fill = brush;
    }

    private void UpdateProgress()
    {
        double hostHeight = ReadHost.ActualHeight > 0 ? ReadHost.ActualHeight : ActualHeight;
        double trackHeight = Math.Max(0, hostHeight - 24);
        if (trackHeight <= 0)
            trackHeight = Math.Max(0, Height - 24);
        double ratio = _engine.ContentHeight <= 0 ? 0 : Math.Clamp(_engine.Offset / _engine.ContentHeight, 0, 1);
        ProgressFill.Height = trackHeight * ratio;
        bool busy = _engine.IsPlaying || _engine.IsCountingDown || _engine.IsVoiceCoasting;
        ProgressFill.Background = busy ? _progressBusyBrush : _progressIdleBrush;
    }

    private void UpdateEyeline()
    {
        double hostHeight = ReadHost.ActualHeight > 0 ? ReadHost.ActualHeight : ActualHeight;
        double top = Math.Max(10, hostHeight * 0.34 - 6);
        EyelineTick.Margin = new Thickness(7, top, 0, 0);
        bool voiceActive = _engine.Settings.VoiceActivation && (_engine.IsVoiceSpeaking || _engine.VoiceScrollFactor > 0.15);
        EyelineTick.Fill = voiceActive ? _eyelineVoiceBrush : _eyelineAccentBrush;
        bool busy = _engine.IsPlaying || _engine.IsCountingDown || voiceActive;
        double target = busy ? 0.42 : 0.16;
        if (busy != _eyelineBusy)
        {
            _eyelineBusy = busy;
            if (!_engine.LastActionFromKeyboard && SystemParameters.ClientAreaAnimation)
            {
                var anim = new DoubleAnimation(target, TimeSpan.FromMilliseconds(160))
                {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                };
                EyelineTick.BeginAnimation(OpacityProperty, anim);
            }
            else
            {
                EyelineTick.BeginAnimation(OpacityProperty, null);
                EyelineTick.Opacity = target;
            }
        }
    }

    private void UpdateVoiceCue()
    {
        if (!_engine.Settings.VoiceActivation || !_engine.Settings.ShowSpeakingGlow)
        {
            TallyRuleHost.Visibility = Visibility.Collapsed;
            TallyRule.Width = 0;
            return;
        }

        TallyRuleHost.Visibility = Visibility.Visible;
        double factor = _engine.VoiceScrollFactor;
        bool speaking = _engine.IsVoiceSpeaking;
        double open = 0;
        if (speaking || factor > 0.08)
            open = Math.Clamp(Math.Max(factor, speaking ? 0.32 : 0), 0, 1);
        double hostWidth = ReadHost.ActualWidth > 0 ? ReadHost.ActualWidth : Width;
        double maxWidth = Math.Max(0, hostWidth - 28);
        TallyRule.Width = maxWidth * open;
    }

    private void ApplyHoverChrome(ThemePalette palette, bool light)
    {
        Resources["HoverBtnHoverBrush"] = new SolidColorBrush(Color.FromRgb(42, 42, 40));
        Resources["HoverBtnPressBrush"] = new SolidColorBrush(Color.FromRgb(52, 52, 48));
        HoverBar.Background = Brushes.Transparent;
        HoverBar.BorderBrush = Brushes.Transparent;
        HoverDivider.Fill = new SolidColorBrush(Color.FromArgb(26, 255, 255, 255));
        var ink = new SolidColorBrush(Color.FromRgb(247, 246, 242));
        PlayGlyph.Fill = ink;
        SpeedLabel.Foreground = ink;
        foreach (var child in ((StackPanel)HoverBar.Child).Children)
        {
            if (child is Button button && button.Content is Path path)
            {
                if (path.Fill != null && path.Fill != Brushes.Transparent)
                    path.Fill = ink;
                if (path.Stroke != null)
                    path.Stroke = ink;
            }
        }
    }

    private void UpdateSectionHighlight()
    {
        var palette = _engine.Settings.Theme == "light" ? ThemePalette.Light : ThemePalette.Dark;
        SectionButton.Background = _sectionsOpen ? new SolidColorBrush(palette.AccentSoft) : Brushes.Transparent;
        SectionGlyph.Stroke = new SolidColorBrush(_sectionsOpen ? palette.Accent : palette.Text);
    }

    private void ApplyOverlayTips()
    {
        bool hide = _engine.Settings.HideFromScreenRecording;
        PlayButton.ToolTip = hide ? null : (_engine.Settings.VoiceActivation ? "Voice activation is on" : ((_engine.IsPlaying || _engine.IsCountingDown) ? "Pause" : "Play"));
        BackButton.ToolTip = hide ? null : "Scroll back a few lines";
        SpeedDownButton.ToolTip = hide ? null : "Slow down";
        SpeedUpButton.ToolTip = hide ? null : "Speed up";
        SectionButton.ToolTip = hide ? null : "Jump to a cue";
        StopButton.ToolTip = hide ? null : "Stop and open Settings";
        SettingsButton.ToolTip = hide ? null : "Open Settings";
    }

    private void UpdatePlayGlyph()
    {
        bool light = _engine.Settings.Theme == "light";
        var palette = light ? ThemePalette.Light : ThemePalette.Dark;
        bool voice = _engine.Settings.VoiceActivation;
        bool busy = _engine.IsPlaying || _engine.IsCountingDown;
        string key = $"{light}:{voice}:{busy}:{_engine.IsVoiceSpeaking}";
        if (key == _lastGlyphKey)
            return;
        _lastGlyphKey = key;

        if (voice)
        {
            PlayGlyph.Fill = new SolidColorBrush(_engine.IsVoiceSpeaking ? Color.FromRgb(217, 72, 91) : Color.FromRgb(140, 39, 54));
            PlayGlyph.Data = MicGlyphGeometry;
            PlayButton.IsEnabled = false;
            ApplyOverlayTips();
            _wasBusy = false;
            return;
        }

        PlayButton.IsEnabled = true;
        PlayGlyph.Fill = new SolidColorBrush(busy ? Color.FromRgb(217, 72, 91) : Color.FromRgb(247, 246, 242));
        PlayGlyph.Data = busy ? PauseGlyphGeometry : PlayGlyphGeometry;
        if (busy != _wasBusy && !_engine.LastActionFromKeyboard && SystemParameters.ClientAreaAnimation)
        {
            var spring = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.45 };
            var pulse = new DoubleAnimation(0.82, 1, TimeSpan.FromMilliseconds(170)) { EasingFunction = spring };
            PlayGlyphScale.BeginAnimation(ScaleTransform.ScaleXProperty, pulse);
            PlayGlyphScale.BeginAnimation(ScaleTransform.ScaleYProperty, pulse);
        }
        _wasBusy = busy;
        ApplyOverlayTips();
    }

    private void UpdateHoverBar()
    {
        if (_sectionsOpen && !_engine.IsHovering)
            CloseSections(animate: false);
        bool show = _engine.IsHovering && _engine.Settings.ShowHoverControls && _engine.IsVisible && !_sectionsOpen;
        if (show == _hoverShown)
            return;
        _hoverShown = show;
        if (show)
        {
            HoverHost.Visibility = Visibility.Visible;
            HoverHost.IsHitTestVisible = true;
            HoverBar.Visibility = Visibility.Visible;
            StatusStrip.Visibility = Visibility.Collapsed;
            WarningLip.Visibility = Visibility.Collapsed;
            LipRow.Height = new GridLength(40);
            FadeScrollbar(true);
            AnimateHover(true);
            ResizeForHover();
        }
        else if (HoverBar.Visibility == Visibility.Visible || HoverHost.Visibility == Visibility.Visible)
        {
            CloseSections(animate: false);
            FadeScrollbar(false);
            AnimateHover(false, () =>
            {
                HoverBar.Visibility = Visibility.Collapsed;
                HoverHost.IsHitTestVisible = false;
                HoverHost.Visibility = Visibility.Collapsed;
                StatusStrip.Visibility = Visibility.Visible;
                LipRow.Height = new GridLength(HasMicWarning() ? 24 : 0);
                WarningLip.Visibility = HasMicWarning() ? Visibility.Visible : Visibility.Collapsed;
                ResizeForHover();
            });
        }
    }

    private void UpdateCountdown()
    {
        if (_engine.IsCountingDown)
        {
            int digit = Math.Max(1, (int)Math.Ceiling(_engine.CountdownLeft));
            CountdownLabel.Text = digit.ToString();
            if (!_wasCountingDown)
            {
                _wasCountingDown = true;
                _lastCountdownDigit = digit;
                CountdownPill.Visibility = Visibility.Visible;
                if (SystemParameters.ClientAreaAnimation)
                {
                    var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
                    var spring = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.35 };
                    ScriptBlock.BeginAnimation(OpacityProperty, new DoubleAnimation(0.16, TimeSpan.FromMilliseconds(150)) { EasingFunction = ease });
                    CountdownPill.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160)) { EasingFunction = ease });
                    CountdownScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.88, 1, TimeSpan.FromMilliseconds(200)) { EasingFunction = spring });
                    CountdownScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.88, 1, TimeSpan.FromMilliseconds(200)) { EasingFunction = spring });
                }
                else
                {
                    ScriptBlock.Opacity = 0.16;
                    CountdownPill.Opacity = 1;
                }
            }
            else if (digit != _lastCountdownDigit)
            {
                _lastCountdownDigit = digit;
                if (SystemParameters.ClientAreaAnimation)
                {
                    var spring = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.35 };
                    var tick = new DoubleAnimation(1.09, 1, TimeSpan.FromMilliseconds(160)) { EasingFunction = spring };
                    CountdownScale.BeginAnimation(ScaleTransform.ScaleXProperty, tick);
                    CountdownScale.BeginAnimation(ScaleTransform.ScaleYProperty, tick);
                }
            }
        }
        else if (_wasCountingDown)
        {
            _wasCountingDown = false;
            _lastCountdownDigit = -1;
            CountdownPill.Visibility = Visibility.Collapsed;
            if (SystemParameters.ClientAreaAnimation)
            {
                var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
                ScriptBlock.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(140)) { EasingFunction = ease });
            }
            else
            {
                ScriptBlock.BeginAnimation(OpacityProperty, null);
                ScriptBlock.Opacity = 1;
            }
        }
        else
        {
            CountdownPill.Visibility = Visibility.Collapsed;
            if (ScriptBlock.Opacity < 0.99)
                ScriptBlock.Opacity = 1;
        }
    }

    private bool HasMicWarning() =>
        _engine.MicrophoneError != null || (_engine.ShowSilenceHint && _engine.Settings.VoiceActivation);

    private void OnOpenMicClick(object sender, RoutedEventArgs e) =>
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ms-settings:sound") { UseShellExecute = true });

    private void UpdateSilenceHint()
    {
        bool warning = HasMicWarning();
        bool hover = _hoverShown && _engine.Settings.ShowHoverControls;
        StatusStrip.Visibility = hover || warning ? Visibility.Collapsed : Visibility.Visible;
        WarningLip.Visibility = warning && !hover ? Visibility.Visible : Visibility.Collapsed;
        LipRow.Height = new GridLength(hover ? 40 : (warning ? 24 : 0));
        if (_engine.MicrophoneError != null)
        {
            WarningText.Text = "No active mic. Check Sound settings";
            SilenceHint.Visibility = Visibility.Collapsed;
        }
        else if (_engine.ShowSilenceHint && _engine.Settings.VoiceActivation)
        {
            WarningText.Text = "No active mic. Check Sound settings";
            SilenceHint.Visibility = Visibility.Collapsed;
        }
        else if (_engine.IsPlaying || _engine.IsCountingDown || _engine.IsVoiceCoasting)
        {
            StatusText.Text = "Live";
        }
        else
        {
            StatusText.Text = "Armed";
        }
        StatusDot.Fill = new SolidColorBrush(Color.FromRgb(217, 72, 91));
        StatusText.Foreground = new SolidColorBrush(Color.FromArgb(107, 247, 246, 242));
        WaveHost.Visibility = Visibility.Visible;
        _wave?.SetLevel(_engine.AudioLevel, _engine.Settings.VoiceActivation || _engine.IsPlaying);
        if (warning)
        {
            Width = OverlayWidthDip();
            ScriptBlock.Width = Math.Max(40, Width);
            Height = OverlayHeightDip();
            if (_hwnd != IntPtr.Zero && _engine.IsVisible)
                Place(false);
        }
    }

    private void UpdateSectionButton()
    {
        bool has = ScriptSections.Parse(_engine.Settings.Script).Count > 0;
        SectionButton.Visibility = has ? Visibility.Visible : Visibility.Collapsed;
        if (!has)
            CloseSections(animate: false);
    }

    private void AnimateRestyle()
    {
        if (!SystemParameters.ClientAreaAnimation)
            return;
        double target = _engine.IsCountingDown ? 0.16 : 1;
        var fade = new DoubleAnimation(target * 0.80, target, TimeSpan.FromMilliseconds(160))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        ScriptBlock.BeginAnimation(OpacityProperty, fade);
    }

    private void AnimateHover(bool show, Action? done = null)
    {
        HoverBar.BeginAnimation(OpacityProperty, null);
        if (!SystemParameters.ClientAreaAnimation)
        {
            _hoverFade.Snap(show ? 1 : 0);
            done?.Invoke();
            return;
        }

        _hoverFade.AnimateTo(show ? 1 : 0);
        if (!show && done != null)
        {
            var wait = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(180) };
            wait.Tick += (_, _) =>
            {
                wait.Stop();
                done();
            };
            wait.Start();
        }
    }

    private void AnimateSectionPanel(bool open)
    {
        if (!SystemParameters.ClientAreaAnimation)
        {
            SectionPanel.BeginAnimation(OpacityProperty, null);
            SectionPanel.Opacity = open ? 1 : 0;
            SectionScale.ScaleX = 1;
            SectionScale.ScaleY = 1;
            SectionShift.Y = 0;
            SectionPanel.Visibility = Visibility.Visible;
            CueHost.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            return;
        }

        if (open)
        {
            CueHost.Visibility = Visibility.Visible;
            SectionPanel.Visibility = Visibility.Visible;
            var fadeEase = new CubicEase { EasingMode = EasingMode.EaseOut };
            var spring = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.30 };
            SectionPanel.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(140)) { EasingFunction = fadeEase });
            SectionScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(180)) { EasingFunction = spring });
            SectionScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(180)) { EasingFunction = spring });
            SectionShift.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(180)) { EasingFunction = spring });
        }
        else
        {
            var exitEase = new CubicEase { EasingMode = EasingMode.EaseOut };
            var fade = new DoubleAnimation(0, TimeSpan.FromMilliseconds(105)) { EasingFunction = exitEase };
            fade.Completed += (_, _) =>
            {
                if (!_sectionsOpen)
                {
                    SectionPanel.Visibility = Visibility.Collapsed;
                    CueHost.Visibility = Visibility.Collapsed;
                }
            };
            SectionPanel.BeginAnimation(OpacityProperty, fade);
            SectionScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.95, TimeSpan.FromMilliseconds(105)) { EasingFunction = exitEase });
            SectionScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.95, TimeSpan.FromMilliseconds(105)) { EasingFunction = exitEase });
            SectionShift.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-5, TimeSpan.FromMilliseconds(105)) { EasingFunction = exitEase });
        }
    }

    private void CloseSections(bool animate)
    {
        bool wasOpen = _sectionsOpen || CueHost.Visibility == Visibility.Visible;
        _sectionsOpen = false;
        UpdateSectionHighlight();
        if (animate && CueHost.Visibility == Visibility.Visible)
            AnimateSectionPanel(false);
        SectionPanel.BeginAnimation(OpacityProperty, null);
        SectionPanel.Opacity = 0;
        SectionPanel.Visibility = Visibility.Collapsed;
        CueHost.Visibility = Visibility.Collapsed;
        if (wasOpen)
            ResizeForCues();
        UpdateHoverBar();
    }

    private void OnWheel(object sender, MouseWheelEventArgs e)
    {
        double notches = e.Delta / 120.0;
        _engine.Nudge(notches * 10.0 * 2.0);
        FadeScrollbar(true);
        _scrollReveal.Stop();
        _scrollReveal.Start();
        e.Handled = true;
    }

    private void OnPlayClick(object sender, RoutedEventArgs e) => _engine.TogglePlay(fromKeyboard: false);
    private void OnBackClick(object sender, RoutedEventArgs e) => _engine.ScrollBack();
    private void OnSpeedDownClick(object sender, RoutedEventArgs e)
    {
        _engine.DecreaseSpeed();
        UpdateHoverSpeed();
        _onLayoutSaved();
    }
    private void OnSpeedUpClick(object sender, RoutedEventArgs e)
    {
        _engine.IncreaseSpeed();
        UpdateHoverSpeed();
        _onLayoutSaved();
    }
    private void UpdateHoverSpeed() => SpeedLabel.Text = ((int)_engine.Settings.Speed).ToString();
    private void OnSettingsClick(object sender, RoutedEventArgs e) => _openSettings();

    private void OnStopClick(object sender, RoutedEventArgs e)
    {
        _engine.Pause();
        _openSettings();
    }

    private void OnSectionClick(object sender, RoutedEventArgs e)
    {
        if (_sectionsOpen)
        {
            CloseSections(animate: true);
            return;
        }

        _sectionsOpen = true;
        UpdateSectionHighlight();
        SectionList.Children.Clear();
        bool light = _engine.Settings.Theme == "light";
        var palette = light ? ThemePalette.Light : ThemePalette.Dark;
        var rowStyle = (Style)FindResource("SectionRowButton");
        var sections = ScriptSections.Parse(_engine.Settings.Script);
        int current = ScriptSections.CurrentIndex(
            sections,
            index => ScriptLayout.OffsetForIndex(_engine.Settings, index),
            _engine.Offset);
        CueCountLabel.Text = sections.Count == 0 ? "" : (current + 1) + " / " + sections.Count;
        CueCountLabel.Foreground = new SolidColorBrush(palette.Secondary);
        for (int i = 0; i < sections.Count; i++)
        {
            var captured = sections[i];
            bool active = i == current;
            var copy = new StackPanel();
            var titleRow = new DockPanel();
            titleRow.Children.Add(new TextBlock
            {
                Text = (i + 1).ToString(),
                FontFamily = new FontFamily(new Uri("pack://application:,,,/"), "./Assets/Fonts/#JetBrains Mono"),
                FontSize = 11,
                Width = 18,
                Foreground = new SolidColorBrush(active ? palette.Accent : palette.Tertiary),
                VerticalAlignment = VerticalAlignment.Center
            });
            titleRow.Children.Add(new TextBlock
            {
                Text = captured.Title,
                FontSize = 12,
                FontWeight = active ? FontWeights.SemiBold : FontWeights.Medium,
                Foreground = new SolidColorBrush(palette.Text),
                TextWrapping = TextWrapping.Wrap
            });
            copy.Children.Add(titleRow);
            if (!string.IsNullOrWhiteSpace(captured.Preview))
            {
                copy.Children.Add(new TextBlock
                {
                    Text = captured.Preview,
                    FontSize = 10.5,
                    Margin = new Thickness(18, 1, 0, 0),
                    Foreground = new SolidColorBrush(palette.Secondary),
                    TextWrapping = TextWrapping.Wrap
                });
            }
            var button = new Button
            {
                Style = rowStyle,
                MinHeight = string.IsNullOrWhiteSpace(captured.Preview) ? 28 : 40,
                Content = copy,
                Background = active ? new SolidColorBrush(palette.AccentSoft) : Brushes.Transparent,
                Foreground = new SolidColorBrush(palette.Text),
                ToolTip = _engine.Settings.HideFromScreenRecording ? null : captured.Title
            };
            button.Click += (_, _) =>
            {
                _engine.JumpTo(ScriptLayout.OffsetForIndex(_engine.Settings, captured.StartIndex));
                CloseSections(animate: true);
            };
            SectionList.Children.Add(button);
        }
        if (_hoverShown)
        {
            _hoverShown = false;
            HoverBar.BeginAnimation(OpacityProperty, null);
            HoverBar.Opacity = 0;
            HoverBar.Visibility = Visibility.Collapsed;
            HoverHost.IsHitTestVisible = false;
            HoverHost.Visibility = Visibility.Collapsed;
            _hoverExtra = 0;
        }
        CueHost.Visibility = Visibility.Visible;
        SectionPanel.Visibility = Visibility.Visible;
        CueHost.UpdateLayout();
        _cueExtra = MeasureCueExtra();
        ResizeForCues();
        AnimateSectionPanel(true);
    }

    private void OnCueHeaderClick(object sender, MouseButtonEventArgs e)
    {
        CloseSections(animate: true);
        e.Handled = true;
    }

    private double OverlayHeightDip()
    {
        if (IsArmedIdle())
            return 28;
        return _engine.Settings.Height + (_hoverShown ? 40 : (HasMicWarning() ? 24 : 0)) + (_sectionsOpen ? _cueExtra : 0);
    }

    private double OverlayWidthDip()
    {
        if (IsArmedIdle())
            return 160;
        double width = Math.Max(160, _engine.Settings.Width);
        if (!HasMicWarning())
            return width;
        WarningText.Measure(new Size(double.PositiveInfinity, 24));
        return Math.Max(width, WarningText.DesiredSize.Width + 88);
    }

    private double MeasureHoverExtra()
    {
        HoverHost.Measure(new Size(Math.Max(40, Width), double.PositiveInfinity));
        return Math.Max(0, HoverHost.DesiredSize.Height);
    }

    private void ResizeForHover()
    {
        _hoverExtra = _hoverShown && _engine.Settings.ShowHoverControls ? MeasureHoverExtra() : 0;
        Height = OverlayHeightDip();
        if (_hwnd != IntPtr.Zero && _engine.IsVisible)
            Place(false);
        else
            ShapeWindow();
    }

    private double MeasureCueExtra()
    {
        CueHost.Measure(new Size(Math.Max(40, Width), double.PositiveInfinity));
        return Math.Max(0, CueHost.DesiredSize.Height);
    }

    private void ResizeForCues()
    {
        if (!_sectionsOpen)
            _cueExtra = 0;
        Height = OverlayHeightDip();
        if (_hwnd != IntPtr.Zero && _engine.IsVisible)
            Place(false);
        else
            ShapeWindow();
    }

    private void OnDragStart(object sender, MouseButtonEventArgs e)
    {
        if (!_engine.Settings.Floating || IsInsideButton(e.OriginalSource as DependencyObject))
            return;
        if (_sectionsOpen)
            CloseSections(animate: false);
        GetWindowRect(out var rect);
        Win32.GetCursorPos(out var pt);
        _dragStartX = pt.X;
        _dragStartY = pt.Y;
        _dragOriginX = rect.Left;
        _dragOriginY = rect.Top;
        _dragOriginW = rect.Width;
        _dragOriginH = rect.Height;
        _resizeEdge = HitEdge(e.GetPosition(this));
        _resizing = _resizeEdge.Length > 0;
        _dragging = !_resizing;
        CaptureMouse();
        e.Handled = true;
    }

    private void OnDragMove(object sender, MouseEventArgs e)
    {
        if (_engine.Settings.Floating && !_dragging && !_resizing)
        {
            Cursor = HitEdge(e.GetPosition(this)) switch
            {
                "left" or "right" => Cursors.SizeWE,
                "top" or "bottom" => Cursors.SizeNS,
                "topleft" or "bottomright" => Cursors.SizeNWSE,
                "topright" or "bottomleft" => Cursors.SizeNESW,
                _ => Cursors.SizeAll
            };
        }

        if (!_dragging && !_resizing)
            return;

        Win32.GetCursorPos(out var pt);
        int dx = pt.X - _dragStartX;
        int dy = pt.Y - _dragStartY;
        int x = _dragOriginX;
        int y = _dragOriginY;
        int w = _dragOriginW;
        int h = _dragOriginH;
        if (_dragging)
        {
            x += dx;
            y += dy;
        }
        else
        {
            if (_resizeEdge.Contains("left"))
            {
                x += dx;
                w -= dx;
            }
            if (_resizeEdge.Contains("right"))
                w += dx;
            if (_resizeEdge.Contains("top"))
            {
                y += dy;
                h -= dy;
            }
            if (_resizeEdge.Contains("bottom"))
                h += dy;
            w = Math.Max(150, w);
            h = Math.Max(80, h);
        }
        MoveTo(x, y, w, h);
        ShapeWindow();
    }

    private void OnDragEnd(object sender, MouseButtonEventArgs e)
    {
        if (!_dragging && !_resizing)
            return;
        ReleaseMouseCapture();
        GetWindowRect(out var rect);
        uint dpi = Win32.GetDpiForWindow(_hwnd);
        if (dpi == 0) dpi = 96;
        double scale = dpi / 96.0;
        _engine.Settings.FloatLeft = rect.Left / scale;
        _engine.Settings.FloatTop = rect.Top / scale;
        if (_resizing)
        {
            _engine.Settings.Width = Math.Clamp(rect.Width / scale, 150, 600);
            _engine.Settings.Height = Math.Clamp(rect.Height / scale, 80, 500);
            _engine.NotifyLayout();
        }
        else
        {
            _engine.Notify();
        }
        _onLayoutSaved();
        _dragging = false;
        _resizing = false;
        _resizeEdge = "";
    }

    private string HitEdge(Point p)
    {
        const double grip = 14;
        bool left = p.X <= grip;
        bool right = p.X >= ActualWidth - grip;
        bool top = p.Y <= grip;
        bool bottom = p.Y >= ActualHeight - grip;
        if (top && left) return "topleft";
        if (top && right) return "topright";
        if (bottom && left) return "bottomleft";
        if (bottom && right) return "bottomright";
        if (left) return "left";
        if (right) return "right";
        if (top) return "top";
        if (bottom) return "bottom";
        return "";
    }

    private static bool IsInsideButton(DependencyObject? source)
    {
        while (source != null)
        {
            if (source is Button)
                return true;
            source = VisualTreeHelper.GetParent(source);
        }
        return false;
    }

    private void UpdateRenderLoop()
    {
        bool want = (_engine.IsPlaying || _engine.IsCountingDown || _engine.IsVoiceCoasting) && _engine.IsVisible;
        if (want == _rendering)
            return;
        _rendering = want;
        if (want)
            CompositionTarget.Rendering += OnRender;
        else
            CompositionTarget.Rendering -= OnRender;
    }

    private void OnRender(object? sender, EventArgs e)
    {
        _engine.Tick();
    }

    public void Place(bool animate)
    {
        if (_hwnd == IntPtr.Zero)
            return;

        TargetFrame(out int x, out int y, out int w, out int h);

        if (!_placed || !animate || !SystemParameters.ClientAreaAnimation)
        {
            MoveTo(x, _engine.IsVisible ? y : y - h, w, h);
            _placed = true;
            ShapeWindow();
            return;
        }

        GetWindowRect(out var current);
        StartAnim(current.Left, current.Top, current.Width, current.Height, x, y, w, h, false, 200, true);
    }

    private void Slide(bool show, bool animate)
    {
        if (_hwnd == IntPtr.Zero)
        {
            if (show) Show();
            else Hide();
            return;
        }

        TargetFrame(out int x, out int shownY, out int w, out int h);
        int hiddenY = shownY - h;

        if (!animate)
        {
            _animTimer.Stop();
            if (show)
            {
                Show();
                MoveTo(x, shownY, w, h);
                ShapeWindow();
            }
            else
            {
                Hide();
            }
            UpdateRenderLoop();
            return;
        }

        if (show)
        {
            Show();
            Win32.SetWindowPos(_hwnd, InsertAfter(), x, hiddenY, w, h, Win32.SwpNoactivate | Win32.SwpShowwindow);
            StartAnim(x, hiddenY, w, h, x, shownY, w, h, false, 180, false);
        }
        else
        {
            GetWindowRect(out var current);
            StartAnim(current.Left, current.Top, current.Width, current.Height, x, hiddenY, w, h, true, 180, false);
        }
        UpdateRenderLoop();
    }

    private void TargetFrame(out int x, out int y, out int w, out int h)
    {
        var displays = Win32.EnumerateDisplays();
        DisplayInfo display = Win32.ResolveDisplay(displays, _engine.Settings.SelectedScreenId, _engine.Settings.SelectedScreenIndex);
        _engine.Settings.SelectedScreenId = display.Id;
        _engine.Settings.SelectedScreenIndex = Math.Max(0, displays.FindIndex(d => d.Id == display.Id));

        uint dpi = Win32.GetDpiForWindow(_hwnd);
        if (dpi == 0) dpi = 96;
        double scale = dpi / 96.0;
        w = Math.Max(1, (int)Math.Round(OverlayWidthDip() * scale));
        h = Math.Max(1, (int)Math.Round(OverlayHeightDip() * scale));

        if (_engine.Settings.Floating)
        {
            if (_engine.Settings.FloatLeft == null || _engine.Settings.FloatTop == null)
            {
                x = display.Work.Left + Math.Max(0, (display.Work.Width - w) / 2);
                y = display.Work.Top + Math.Max(0, (display.Work.Height - h) / 3);
            }
            else
            {
                x = (int)Math.Round(_engine.Settings.FloatLeft.Value * scale);
                y = (int)Math.Round(_engine.Settings.FloatTop.Value * scale);
            }
            Win32.ClampFloating(ref x, ref y, w, h, displays);
            return;
        }

        double a = _engine.Settings.HorizontalAlignment switch
        {
            "left" => 0,
            "right" => 1,
            _ => 0.5
        };
        int pad = (int)Math.Round(20 * scale);
        x = display.Bounds.Left + pad + (int)Math.Round((display.Bounds.Width - w - pad * 2) * a);
        y = display.Bounds.Top;
    }

    private void StartAnim(int fromX, int fromY, int fromW, int fromH, int toX, int toY, int toW, int toH, bool hideAfter, int durationMs, bool easeInOut)
    {
        _animFromX = fromX; _animFromY = fromY; _animFromW = fromW; _animFromH = fromH;
        _animToX = toX; _animToY = toY; _animToW = toW; _animToH = toH;
        _hideAfterAnim = hideAfter;
        _animClock.Restart();
        _animDuration = durationMs;
        _animEaseInOut = easeInOut;
        _animTimer.Start();
    }

    private int _animDuration = 180;
    private bool _animEaseInOut;

    private void OnAnimTick(object? sender, EventArgs e)
    {
        double t = Math.Clamp(_animClock.Elapsed.TotalMilliseconds / _animDuration, 0, 1);
        double eased = _animEaseInOut ? EaseInOut(t) : EaseOut(t);
        int x = Lerp(_animFromX, _animToX, eased);
        int y = Lerp(_animFromY, _animToY, eased);
        int w = Lerp(_animFromW, _animToW, eased);
        int h = Lerp(_animFromH, _animToH, eased);
        MoveTo(x, y, w, h);
        if (t >= 1)
        {
            _animTimer.Stop();
            ShapeWindow();
            if (_hideAfterAnim)
                Hide();
        }
    }

    private void MoveTo(int x, int y, int w, int h)
    {
        Win32.SetWindowPos(_hwnd, InsertAfter(), x, y, w, h, Win32.SwpNoactivate | Win32.SwpShowwindow);
    }

    private IntPtr InsertAfter() => new(_stayOnTop ? Win32.HwndTopmost : Win32.HwndNotopmost);

    private void ShapeWindow()
    {
        if (_hwnd == IntPtr.Zero)
            return;
        GetWindowRect(out var rect);
        uint dpi = Win32.GetDpiForWindow(_hwnd);
        if (dpi == 0) dpi = 96;
        int radius = Math.Max(10, (int)Math.Round(18 * dpi / 96.0));
        if (IsArmedIdle())
        {
            int pillRadius = Math.Max(8, (int)Math.Round(14 * dpi / 96.0));
            Win32.ShapeOverlay(_hwnd, rect.Width, rect.Height, pillRadius, true);
            return;
        }
        Win32.ShapeOverlay(_hwnd, rect.Width, rect.Height, radius, _engine.Settings.Floating);
    }

    private bool IsArmedIdle() =>
        !_engine.IsPlaying && !_engine.IsCountingDown && !_engine.IsHovering && !_sectionsOpen && !_engine.IsVoiceCoasting && !_engine.Settings.VoiceActivation && !_engine.ShowSilenceHint && _engine.MicrophoneError == null;

    private void ApplyHudState()
    {
        bool armed = IsArmedIdle();
        ArmedPill.Visibility = armed ? Visibility.Visible : Visibility.Collapsed;
        ReadHost.Opacity = armed ? 0 : 1;
        StatusStrip.Opacity = armed ? 0 : 1;
        HoverHost.Opacity = armed ? 0 : 1;
        InnerHairline.Opacity = armed ? 0 : 1;
    }

    private void ApplyFocalMask()
    {
        var mask = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
        mask.GradientStops.Add(new GradientStop(Color.FromArgb(90, 255, 255, 255), 0));
        mask.GradientStops.Add(new GradientStop(Color.FromArgb(255, 255, 255, 255), 0.18));
        mask.GradientStops.Add(new GradientStop(Color.FromArgb(255, 255, 255, 255), 0.36));
        mask.GradientStops.Add(new GradientStop(Color.FromArgb(115, 255, 255, 255), 0.72));
        mask.GradientStops.Add(new GradientStop(Color.FromArgb(70, 255, 255, 255), 1));
        ReadHost.OpacityMask = mask;
        ScriptBlock.OpacityMask = null;
        ApplyHudState();
    }

    private void FadeScrollbar(bool show)
    {
        if (!_engine.Settings.ShowProgressBar)
        {
            ProgressTrack.Opacity = 0;
            return;
        }

        _scrollVisible = show;
        if (!SystemParameters.ClientAreaAnimation)
        {
            ProgressTrack.BeginAnimation(OpacityProperty, null);
            ProgressTrack.Opacity = show ? 1 : 0;
            return;
        }

        var anim = new DoubleAnimation(show ? 1 : 0, TimeSpan.FromMilliseconds(160))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        ProgressTrack.BeginAnimation(OpacityProperty, anim);
    }

    private void ApplyCaptureAffinity()
    {
        if (_hwnd == IntPtr.Zero)
            return;
        _captureStatus = CaptureAffinity.Apply(_hwnd, _engine.Settings.HideFromScreenRecording);
    }

    private void GetWindowRect(out Win32.Rect rect)
    {
        rect = default;
        NativeMethods.GetWindowRect(_hwnd, out rect);
    }

    private static int Lerp(int a, int b, double t) => (int)Math.Round(a + (b - a) * t);
    private static double EaseOut(double t) => 1 - Math.Pow(1 - t, 3);
    private static double EaseInOut(double t) => t < 0.5 ? 4 * t * t * t : 1 - Math.Pow(-2 * t + 2, 3) / 2;

    private static class NativeMethods
    {
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out Win32.Rect lpRect);
    }
}

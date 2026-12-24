using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Navigation;
using System.Windows.Threading;
using Microsoft.Win32;
using Sotto.Controls;
using Sotto.Model;
using Sotto.Native;
using Sotto.Helpers;
using Sotto.Overlay;
using Sotto.Services;

namespace Sotto.Settings;

public partial class SettingsWindow : Window
{
    private static readonly Regex CuePattern = new(@"\[[^\]]+\]", RegexOptions.Compiled);

    private readonly PrompterEngine _engine;
    private readonly Action _onChanged;
    private readonly Func<bool, bool> _setVoice;
    private readonly Action<bool> _setShortcuts;
    private readonly Func<string> _hotkeyStatus;
    private readonly DispatcherTimer _pasteBadgeTimer = new() { Interval = TimeSpan.FromSeconds(2.6) };
    private bool _loading = true;
    private bool _highlighting;
    private bool _alertOpen;
    private string _tab = "script";
    private ThemePalette _palette = ThemePalette.Dark;
    private string? _capturingShortcut;
    private string _scriptFilter = "";
    private string _cueSignature = "";
    private Sotto.Helpers.SpringAnimator? _railSpring;
    private string _openPopover = "";

    public SettingsWindow(
        PrompterEngine engine,
        Action onChanged,
        Func<bool, bool> setVoice,
        Action<bool> setShortcuts,
        Func<string> hotkeyStatus)
    {
        _engine = engine;
        _onChanged = onChanged;
        _setVoice = setVoice;
        _setShortcuts = setShortcuts;
        _hotkeyStatus = hotkeyStatus;
        InitializeComponent();
        VersionLabel.Text = "Sotto " + (typeof(SettingsWindow).Assembly.GetName().Version?.ToString(3) ?? "2.1.0");
        FontSegment.SetItems(
        [
            new SegmentedItem { Label = "Sans", Value = "default", FontFamily = new FontFamily(new Uri("pack://application:,,,/"), "./Assets/Fonts/#Figtree") },
            new SegmentedItem { Label = "Serif", Value = "serif", FontFamily = new FontFamily(new Uri("pack://application:,,,/"), "./Assets/Fonts/#EB Garamond") },
            new SegmentedItem { Label = "Rounded", Value = "rounded" },
            new SegmentedItem { Label = "Mono", Value = "monospaced", FontFamily = new FontFamily(new Uri("pack://application:,,,/"), "./Assets/Fonts/#JetBrains Mono") }
        ]);
        AlignSegment.SetItems(
        [
            new SegmentedItem { Label = "Left", Value = "leading" },
            new SegmentedItem { Label = "Center", Value = "center" },
            new SegmentedItem { Label = "Right", Value = "trailing" }
        ]);
        ThemeSegment.SetItems(
        [
            new SegmentedItem { Label = "Warm Pearl", Value = "light" },
            new SegmentedItem { Label = "Smoked Carbon", Value = "dark" }
        ]);
        ModeSegment.SetItems(
        [
            new SegmentedItem { Label = "Scroll", Value = "scroll" },
            new SegmentedItem { Label = "Beat", Value = "beat" }
        ]);
        PosSegment.SetItems(
        [
            new SegmentedItem { Label = "Left", Value = "left" },
            new SegmentedItem { Label = "Center", Value = "center" },
            new SegmentedItem { Label = "Right", Value = "right" }
        ]);
        DataObject.AddPastingHandler(ScriptEditor, OnScriptPaste);
        _pasteBadgeTimer.Tick += (_, _) =>
        {
            _pasteBadgeTimer.Stop();
            HidePasteBadge();
        };
        PreviewKeyDown += OnPreviewKeyDown;
        SizeChanged += (_, _) =>
        {
            ApplyResponsiveLayout();
            ClampPopovers();
        };
        LayoutPreviewHost.SizeChanged += (_, _) => RefreshPreviews();
        _engine.Changed += OnEngineChanged;
        Loaded += (_, _) =>
        {
            PlaceClearOfOverlay();
            PullFromEngine();
            SelectTab("script", animate: false);
            ApplyResponsiveLayout();
            ApplyStudioTips();
            _loading = false;
            Shell.Opacity = 1;
            AnimateOpen();
        };
        _engine.LayoutChanged += OnEngineLayout;
        Closed += (_, _) =>
        {
            _pasteBadgeTimer.Stop();
            _engine.Changed -= OnEngineChanged;
            _engine.LayoutChanged -= OnEngineLayout;
        };
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        int dark = _engine.Settings.Theme == "light" ? 0 : 1;
        Win32.DwmSetWindowAttribute(hwnd, Win32.DwmwaUseImmersiveDarkMode, ref dark, sizeof(int));
        int corner = Win32.DwmwcpRound;
        Win32.DwmSetWindowAttribute(hwnd, Win32.DwmwaWindowCornerPreference, ref corner, sizeof(int));
        ApplyPaperChrome(hwnd, _engine.Settings.Theme == "light");
        ApplyCaptureAffinity();
    }

    public bool HideFromCapture => _engine.Settings.HideFromScreenRecording;

    public void ApplyCaptureAffinity()
    {
        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        var status = CaptureAffinity.Apply(hwnd, _engine.Settings.HideFromScreenRecording);
        if (CaptureStatusLabel != null)
            CaptureStatusLabel.Text = CaptureAffinity.Describe(_engine.Settings.HideFromScreenRecording, status);
    }

    public void CycleCaptureAffinity()
    {
        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        CaptureAffinity.Cycle(hwnd, _engine.Settings.HideFromScreenRecording);
        ApplyCaptureAffinity();
    }

    public void RefreshMicrophones()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(RefreshMicrophones);
            return;
        }
        bool prev = _loading;
        _loading = true;
        FillMics();
        _loading = prev;
    }

    public void SetModalScrim(bool visible)
    {
        if (ModalScrim == null)
            return;
        if (!SystemParameters.ClientAreaAnimation)
        {
            ModalScrim.BeginAnimation(OpacityProperty, null);
            ModalScrim.Opacity = visible ? 1 : 0;
            ModalScrim.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            return;
        }

        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        if (visible)
        {
            ModalScrim.Visibility = Visibility.Visible;
            ModalScrim.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(120)) { EasingFunction = ease });
        }
        else
        {
            var anim = new DoubleAnimation(0, TimeSpan.FromMilliseconds(100)) { EasingFunction = ease };
            anim.Completed += (_, _) => ModalScrim.Visibility = Visibility.Collapsed;
            ModalScrim.BeginAnimation(OpacityProperty, anim);
        }
    }

    public void ShowMicrophoneAlert()
    {
        var error = _engine.MicrophoneError;
        if (_alertOpen || error == null)
            return;

        _alertOpen = true;
        _engine.ClearMicrophoneError();
        SetMicStatus(error.Title + ": " + error.Message);
        try
        {
            ConfirmWindow.Ask(
                this,
                error.Title,
                error.Message,
                "OK",
                _engine.Settings.Theme == "light");
        }
        finally
        {
            _alertOpen = false;
        }
    }

    private void SetMicStatus(string? text)
    {
        if (MicStatusText == null)
            return;
        if (string.IsNullOrWhiteSpace(text))
        {
            MicStatusText.Text = "";
            MicStatusText.Visibility = Visibility.Collapsed;
        }
        else
        {
            MicStatusText.Text = text;
            MicStatusText.Visibility = Visibility.Visible;
        }
    }

    private void ApplyResponsiveLayout()
    {
        if (SidebarBorder.Visibility == Visibility.Visible && SidebarColumn.Width.Value > 0)
            SidebarColumn.Width = new GridLength(230);
        ScriptEditorCol.Width = new GridLength(1, GridUnitType.Star);
        ScriptListCol.Width = new GridLength(0);
    }

    private void OnEngineLayout()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(OnEngineLayout);
            return;
        }
        _loading = true;
        WidthSlider.Value = _engine.Settings.Width;
        HeightSlider.Value = _engine.Settings.Height;
        FloatCheck.IsChecked = _engine.Settings.Floating;
        _loading = false;
        RefreshLabels();
        RefreshVisibility();
    }

    private void PlaceClearOfOverlay()
    {
        var work = SystemParameters.WorkArea;
        MinWidth = Math.Min(460, Math.Max(360, work.Width - 16));
        MinHeight = Math.Min(380, work.Height - 16);
        Width = Math.Min(980, Math.Max(MinWidth, work.Width - 16));
        Height = Math.Min(700, work.Height - 16);
        Left = work.Left + Math.Max(0, (work.Width - Width) / 2);
        double overlayBand = Math.Max(220, _engine.Settings.Height + 72);
        Top = work.Top + overlayBand;
        Height = Math.Min(Height, Math.Max(MinHeight, work.Bottom - Top - 8));
    }

    private void OnEngineChanged()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(OnEngineChanged);
            return;
        }

        bool busy = _engine.IsPlaying || _engine.IsCountingDown || _engine.IsListening;
        PlayLabel.Text = busy ? "Pause" : "Play";
        PlayFooterGlyph.Data = Geometry.Parse(busy
            ? "M2,1.5 L4,1.5 L4,8.5 L2,8.5 Z M6,1.5 L8,1.5 L8,8.5 L6,8.5 Z"
            : "M2.2,1.2 L2.2,8.8 L8.6,5 Z");
        PlayLiveDot.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        PlayButton.IsEnabled = true;
        RefreshShowHideChrome();
        ApplyStudioTips();
        RefreshSpeedChrome();
        UpdateMeter();
        RefreshWordCount();
        RefreshCueHighlight();
        RefreshPreviews();
        if (!_loading && GetEditorText() != _engine.Settings.Script)
        {
            _loading = true;
            SetEditorText(_engine.Settings.Script);
            RefreshScriptList();
            RefreshSections();
            _loading = false;
        }
        if (_engine.MicrophoneError != null)
            ShowMicrophoneAlert();
    }

    private void PullFromEngine()
    {
        _loading = true;
        var s = _engine.Settings;
        SetEditorText(s.Script);
        RefreshScriptList();
        RefreshWordCount();
        RefreshSections();
        FontSizeSlider.Value = s.FontSize;
        LineSpacingSlider.Value = s.LineSpacing;
        TopFadeCheck.IsChecked = s.EnableTopFade;
        BottomFadeCheck.IsChecked = s.EnableBottomFade;
        TopFadeSlider.Value = s.TopFadeHeight;
        BottomFadeSlider.Value = s.BottomFadeHeight;
        WidthSlider.Value = s.Width;
        HeightSlider.Value = s.Height;
        HoverPauseCheck.IsChecked = s.PauseOnHover;
        PauseCueCheck.IsChecked = s.HonorPauseCues;
        HoverControlsCheck.IsChecked = s.ShowHoverControls;
        ProgressCheck.IsChecked = s.ShowProgressBar;
        CaptureCheck.IsChecked = s.HideFromScreenRecording;
        FloatCheck.IsChecked = s.Floating;
        CountdownCheck.IsChecked = s.CountdownEnabled;
        CountdownSlider.Value = Math.Max(1, s.CountdownSeconds);
        VoiceCheck.IsChecked = s.VoiceActivation;
        GlowCheck.IsChecked = s.ShowSpeakingGlow;
        FillMics();
        ThresholdSlider.Value = s.AudioThreshold;
        ShortcutsCheck.IsChecked = s.EnableGlobalKeyboardShortcuts;
        IncrementSlider.Value = s.SpeedIncrement;
        ScrollAmountSlider.Value = s.ManualScrollAmount;
        ApplyChrome(s.Theme == "light");
        FillScreens();
        var displays = Win32.EnumerateDisplays();
        var chosen = Win32.ResolveDisplay(displays, s.SelectedScreenId, s.SelectedScreenIndex);
        int screenIndex = Math.Max(0, displays.FindIndex(d => d.Id == chosen.Id));
        ScreenBox.SelectedIndex = Math.Clamp(screenIndex, 0, Math.Max(0, ScreenBox.Items.Count - 1));
        RefreshLabels();
        RefreshTiles();
        RefreshVisibility();
        RefreshPreviews();
        bool busy = _engine.IsPlaying || _engine.IsCountingDown || _engine.IsListening;
        PlayLabel.Text = busy ? "Pause" : "Play";
        PlayFooterGlyph.Data = Geometry.Parse(busy
            ? "M2,1.5 L4,1.5 L4,8.5 L2,8.5 Z M6,1.5 L8,1.5 L8,8.5 L6,8.5 Z"
            : "M2.2,1.2 L2.2,8.8 L8.6,5 Z");
        PlayLiveDot.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        PlayButton.IsEnabled = true;
        RefreshShowHideChrome();
        _loading = false;
    }

    private void FillScreens()
    {
        ScreenBox.Items.Clear();
        var displays = Win32.EnumerateDisplays();
        foreach (var display in displays)
            ScreenBox.Items.Add(display.Name);
    }

    private void RefreshLabels()
    {
        FontSizeValue.Text = $"{(int)FontSizeSlider.Value} pt";
        LineSpacingValue.Text = $"{(int)LineSpacingSlider.Value} pt";
        TopFadeValue.Text = $"{(int)TopFadeSlider.Value} px";
        BottomFadeValue.Text = $"{(int)BottomFadeSlider.Value} px";
        WidthValue.Text = $"{(int)WidthSlider.Value} px";
        HeightValue.Text = $"{(int)HeightSlider.Value} px";
        FooterSpeedLabel.Text = $"{(int)_engine.Settings.Speed} pt/s";
        ThresholdValue.Text = $"{(int)(ThresholdSlider.Value * 1000)}%";
        IncrementValue.Text = $"{(int)IncrementSlider.Value} pt/s";
        ScrollAmountValue.Text = $"{(int)ScrollAmountSlider.Value} px";
        CountdownValue.Text = $"{(int)CountdownSlider.Value} s";
        HotkeyStatus.Text = _hotkeyStatus();
        RefreshShortcutLabels();
        UpdateMeter();
        UpdateThresholdMarker();
        RefreshWordCount();
    }

    private void RefreshVisibility()
    {
        TopFadePanel.Visibility = TopFadeCheck.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        BottomFadePanel.Visibility = BottomFadeCheck.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        VoiceDetails.Visibility = Visibility.Visible;
        ShortcutDetails.Visibility = Visibility.Visible;
        CountdownPanel.Visibility = Visibility.Visible;
        PosSegment.Visibility = FloatCheck.IsChecked == true ? Visibility.Collapsed : Visibility.Visible;
        DockRow.Visibility = Visibility.Collapsed;
    }

    private void RefreshTiles()
    {
        FontSegment.SelectedValue = _engine.Settings.FontDesign;
        AlignSegment.SelectedValue = _engine.Settings.TextAlignment;
        ThemeSegment.SelectedValue = _engine.Settings.Theme;
        ModeSegment.SelectedValue = _engine.Settings.PromptMode;
        PosSegment.SelectedValue = _engine.Settings.HorizontalAlignment;
        PaintSwatch(ColorTheme, _engine.Settings.TextColor == "theme");
        PaintSwatch(ColorWhite, _engine.Settings.TextColor == "white");
        PaintSwatch(ColorBlack, _engine.Settings.TextColor == "black");
        PaintSwatch(ColorGreen, _engine.Settings.TextColor == "green");
        PaintSwatch(ColorCyan, _engine.Settings.TextColor == "cyan");
        PaintSwatch(ColorYellow, _engine.Settings.TextColor == "yellow");
        PaintSwatch(ColorMagenta, _engine.Settings.TextColor == "magenta");
        PaintTab(TabScript, _tab == "script");
        PaintTab(TabAppearance, _tab == "appearance");
        PaintTab(TabLayout, _tab == "layout");
        PaintTab(TabBehavior, _tab == "behavior");
        PaintTab(TabVoice, _tab == "voice");
        PaintTab(TabShortcuts, _tab == "shortcuts");
        RefreshPreviews();
    }

    private static void PaintSwatch(ColorSwatchDot dot, bool selected) => dot.IsSelected = selected;

    private void PaintTab(Button button, bool selected)
    {
        button.Background = selected ? new SolidColorBrush(_palette.SurfaceHover) : Brushes.Transparent;
        button.Foreground = new SolidColorBrush(selected ? _palette.Text : _palette.Secondary);
        button.FontWeight = selected ? FontWeights.SemiBold : FontWeights.Normal;
    }

    private void UpdateMeter()
    {
        double pct = Math.Clamp(_engine.AudioLevel / 0.1 * 100.0, 0, 100);
        LevelBar.Value = pct;
        LevelLabel.Text = $"{(int)pct}%";
        LevelBar.Foreground = new SolidColorBrush(_engine.IsVoiceSpeaking
            ? _palette.Voice
            : _palette.Secondary);
    }

    private void UpdateThresholdMarker()
    {
        if (MeterHost == null || ThresholdMarker == null || MeterHost.ActualWidth <= 2)
            return;
        double ratio = Math.Clamp(_engine.Settings.AudioThreshold / 0.1, 0, 1);
        double left = Math.Max(0, Math.Min(MeterHost.ActualWidth - 2, ratio * (MeterHost.ActualWidth - 2)));
        ThresholdMarker.Margin = new Thickness(left, 0, 0, 0);
    }

    private void OnMeterHostSizeChanged(object sender, SizeChangedEventArgs e) => UpdateThresholdMarker();

    private void SelectTab(string tab, bool animate = true)
    {
        _tab = tab;
        ScriptPage.Visibility = Visibility.Visible;
        AppearancePage.Visibility = Visibility.Visible;
        LayoutPage.Visibility = Visibility.Visible;
        BehaviorPage.Visibility = Visibility.Visible;
        VoicePage.Visibility = Visibility.Visible;
        ShortcutsPage.Visibility = Visibility.Visible;
        ShowPopover(StylePopover, StylePopoverScale, StylePopoverShift, tab == "appearance", animate);
        ShowPopover(PositionPopover, PositionPopoverScale, PositionPopoverShift, tab == "layout", animate);
        ShowPopover(VoicePopover, VoicePopoverScale, VoicePopoverShift, tab is "voice" or "behavior" or "shortcuts", animate);
        if (tab == "appearance")
            AppearancePage.ScrollToHome();
        else if (tab == "layout")
            LayoutPage.ScrollToHome();
        else if (tab is "voice" or "behavior" or "shortcuts")
            VoicePageScroll.ScrollToHome();
        PaintDockButtons(tab);
        RefreshTiles();
        ClampPopovers();
        Dispatcher.BeginInvoke(ClampPopovers, DispatcherPriority.Loaded);
        if (tab is "voice" or "behavior" or "shortcuts")
            Dispatcher.BeginInvoke(UpdateThresholdMarker);
    }

    private void ClampPopovers()
    {
        double canvas = Math.Max(280, ActualWidth - SidebarColumn.Width.Value - 32);
        double room = Math.Max(240, ActualHeight - 118);
        FitPopover(StylePopover, AppearancePage, canvas, room);
        FitPopover(PositionPopover, LayoutPage, canvas, room);
        FitPopover(VoicePopover, VoicePageScroll, canvas, room);
        PlaceScriptMenu();
    }

    private void PlaceScriptMenu()
    {
        if (ScriptMenuShift == null || DeleteScriptButton == null || StylePopover == null)
            return;
        ScriptMenuShift.X = 0;
        if (StylePopover.Visibility != Visibility.Visible || StylePopover.ActualWidth < 1 || DeleteScriptButton.ActualWidth < 1)
            return;
        Point menuOrigin = DeleteScriptButton.TransformToAncestor(this).Transform(new Point(0, 0));
        Point popOrigin = StylePopover.TransformToAncestor(this).Transform(new Point(0, 0));
        double menuRight = menuOrigin.X + DeleteScriptButton.ActualWidth;
        double menuBottom = menuOrigin.Y + DeleteScriptButton.ActualHeight;
        bool overlaps = menuRight > popOrigin.X
            && menuOrigin.X < popOrigin.X + StylePopover.ActualWidth
            && menuBottom > popOrigin.Y
            && menuOrigin.Y < popOrigin.Y + StylePopover.ActualHeight;
        if (!overlaps)
            return;
        ScriptMenuShift.X = popOrigin.X - 10 - menuRight;
    }

    private static void FitPopover(Border popover, ScrollViewer scroll, double canvas, double room)
    {
        popover.MaxWidth = canvas;
        popover.MaxHeight = room;
        if (popover.Width > canvas)
            popover.Width = canvas;
        if (popover.Visibility != Visibility.Visible)
            return;
        if (Math.Abs(popover.Height - room) > 0.5)
            popover.Height = room;
        scroll.InvalidateMeasure();
    }

    private void OnTabClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string tab })
            SelectTab(tab, animate: false);
    }

    private void OnScriptPaste(object sender, DataObjectPastingEventArgs e)
    {
        if (!e.DataObject.GetDataPresent(DataFormats.UnicodeText) && !e.DataObject.GetDataPresent(DataFormats.Text))
            return;

        string? raw = e.DataObject.GetDataPresent(DataFormats.UnicodeText)
            ? e.DataObject.GetData(DataFormats.UnicodeText) as string
            : e.DataObject.GetData(DataFormats.Text) as string;

        if (raw == null)
            return;

        e.CancelCommand();
        e.Handled = true;

        string normalized = AppSettings.NormalizeNewlines(raw);
        bool wasJson = ScriptPasteFormatter.TryFormatJson(normalized, out string formatted);
        bool wasMarkdown = false;
        if (!wasJson)
        {
            if (ScriptPasteFormatter.LooksLikeMarkdown(normalized))
            {
                formatted = ScriptPasteFormatter.FormatMarkdown(normalized);
                wasMarkdown = formatted != normalized;
            }
            else
            {
                formatted = normalized;
            }
        }

        InsertPlainTextAtSelection(formatted);

        if (wasJson)
            ShowPasteBadge("Extracted from JSON");
        else if (wasMarkdown)
            ShowPasteBadge("Formatted Markdown");
    }

    private void InsertPlainTextAtSelection(string text)
    {
        var before = new TextRange(ScriptEditor.Document.ContentStart, ScriptEditor.Selection.Start).Text.Replace("\r\n", "\n");
        var after = new TextRange(ScriptEditor.Selection.End, ScriptEditor.Document.ContentEnd).Text.Replace("\r\n", "\n");
        if (after.EndsWith('\n'))
            after = after[..^1];

        string combined = before + text + after;
        int caretOffset = before.Length + text.Length;

        SetEditorText(combined);
        var caret = GetPoint(ScriptEditor.Document.ContentStart, caretOffset);
        if (caret != null)
            ScriptEditor.CaretPosition = caret;

        _engine.SetScript(combined);
        RefreshWordCount();
        RefreshSections();
        RefreshScriptList();
        _onChanged();
    }

    private void ShowPasteBadge(string message)
    {
        PasteBadgeLabel.Text = message;
        PasteBadge.Visibility = Visibility.Visible;
        _pasteBadgeTimer.Stop();
        _pasteBadgeTimer.Start();

        if (!SystemParameters.ClientAreaAnimation)
        {
            PasteBadge.BeginAnimation(OpacityProperty, null);
            PasteBadge.Opacity = 1;
            return;
        }

        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        PasteBadge.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(150)) { EasingFunction = ease });
    }

    private void HidePasteBadge()
    {
        if (!SystemParameters.ClientAreaAnimation)
        {
            PasteBadge.BeginAnimation(OpacityProperty, null);
            PasteBadge.Opacity = 0;
            PasteBadge.Visibility = Visibility.Collapsed;
            return;
        }

        var anim = new DoubleAnimation(0, TimeSpan.FromMilliseconds(160)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
        anim.Completed += (_, _) => PasteBadge.Visibility = Visibility.Collapsed;
        PasteBadge.BeginAnimation(OpacityProperty, anim);
    }

    private void OnScriptChanged(object sender, TextChangedEventArgs e)
    {
        if (_loading || _highlighting)
            return;
        var text = GetEditorText();
        ScriptPlaceholder.Visibility = string.IsNullOrEmpty(text) ? Visibility.Visible : Visibility.Collapsed;
        HighlightCues();
        _engine.SetScript(text);
        RefreshWordCount();
        RefreshSections();
        RefreshScriptList();
        _onChanged();
    }

    private string GetEditorText()
    {
        var text = new System.Text.StringBuilder();
        bool first = true;
        foreach (var block in ScriptEditor.Document.Blocks)
        {
            if (block is not Paragraph paragraph)
                continue;
            if (!first)
                text.Append('\n');
            first = false;
            foreach (var inline in paragraph.Inlines)
            {
                if (inline is Run run)
                    text.Append(run.Text);
                else if (inline is InlineUIContainer container && container.Child is Border { Child: TextBlock pill })
                    text.Append(pill.Text);
                else if (inline is LineBreak)
                    text.Append('\n');
            }
        }
        if (text.Length == 0)
        {
            var range = new TextRange(ScriptEditor.Document.ContentStart, ScriptEditor.Document.ContentEnd);
            return range.Text.Replace("\r\n", "\n").TrimEnd('\n');
        }
        return text.ToString().Replace("\r\n", "\n").TrimEnd('\n');
    }

    private void SetEditorText(string text)
    {
        _highlighting = true;
        ScriptEditor.Document.Blocks.Clear();
        ScriptEditor.Document.Blocks.Add(new Paragraph(new Run(text ?? "")));
        ScriptPlaceholder.Visibility = string.IsNullOrEmpty(text) ? Visibility.Visible : Visibility.Collapsed;
        _highlighting = false;
        HighlightCues();
    }

    private void HighlightCues()
    {
        _highlighting = true;
        string text = GetEditorText();
        int caret = CaretOffset();
        ScriptEditor.Document.Blocks.Clear();
        string[] lines = text.Replace("\r\n", "\n").Split('\n');
        foreach (string line in lines)
        {
            var paragraph = new Paragraph
            {
                Margin = new Thickness(0, 0, 0, 10),
                FontFamily = ScriptEditor.FontFamily,
                FontSize = 16
            };
            string trimmed = line.TrimStart();
            bool heading = trimmed.StartsWith('#');
            double size = heading
                ? (trimmed.StartsWith("###") ? 18.0 : trimmed.StartsWith("##") ? 20.0 : 22.0)
                : 16.0;
            int index = 0;
            foreach (Match match in CuePattern.Matches(line))
            {
                if (match.Index > index)
                    paragraph.Inlines.Add(MakeRun(line[index..match.Index], heading, size));
                paragraph.Inlines.Add(MakeCuePill(match.Value));
                index = match.Index + match.Length;
            }
            if (index < line.Length || line.Length == 0)
                paragraph.Inlines.Add(MakeRun(index < line.Length ? line[index..] : "", heading, size));
            ScriptEditor.Document.Blocks.Add(paragraph);
        }
        SetCaretOffset(caret);
        _highlighting = false;
    }

    private Run MakeRun(string text, bool heading, double size) => new(text)
    {
        Foreground = new SolidColorBrush(_palette.Text),
        FontFamily = ScriptEditor.FontFamily,
        FontWeight = heading ? FontWeights.SemiBold : FontWeights.Normal,
        FontSize = size,
        FontStyle = FontStyles.Normal
    };

    private InlineUIContainer MakeCuePill(string cue)
    {
        var label = new TextBlock
        {
            Text = cue,
            FontFamily = ScriptEditor.FontFamily,
            FontSize = 13,
            FontStyle = FontStyles.Normal,
            Foreground = new SolidColorBrush(_palette.Secondary),
            VerticalAlignment = VerticalAlignment.Center
        };
        var pill = new Border
        {
            Background = new SolidColorBrush(_palette.Input),
            CornerRadius = new CornerRadius(9),
            Padding = new Thickness(8, 1, 8, 2),
            Margin = new Thickness(0, 0, 0, 0),
            Child = label
        };
        return new InlineUIContainer(pill) { BaselineAlignment = BaselineAlignment.Center };
    }

    private int CaretOffset()
    {
        var caret = ScriptEditor.CaretPosition;
        int offset = 0;
        foreach (var block in ScriptEditor.Document.Blocks)
        {
            if (block is not Paragraph paragraph)
                continue;
            if (caret.CompareTo(paragraph.ContentStart) < 0)
                return offset;
            foreach (var inline in paragraph.Inlines)
            {
                int length = InlineLength(inline);
                if (caret.CompareTo(inline.ContentEnd) <= 0)
                {
                    if (inline is Run run && caret.CompareTo(run.ContentStart) >= 0)
                    {
                        var local = new TextRange(run.ContentStart, caret);
                        return offset + local.Text.Length;
                    }
                    return offset;
                }
                offset += length;
            }
            offset += 1;
        }
        return offset;
    }

    private void SetCaretOffset(int target)
    {
        int offset = 0;
        foreach (var block in ScriptEditor.Document.Blocks)
        {
            if (block is not Paragraph paragraph)
                continue;
            foreach (var inline in paragraph.Inlines)
            {
                int length = InlineLength(inline);
                if (target <= offset + length)
                {
                    if (inline is Run run)
                    {
                        var point = run.ContentStart.GetPositionAtOffset(Math.Max(0, target - offset), LogicalDirection.Forward);
                        if (point != null)
                            ScriptEditor.CaretPosition = point;
                    }
                    else
                    {
                        ScriptEditor.CaretPosition = inline.ElementEnd;
                    }
                    return;
                }
                offset += length;
            }
            offset += 1;
        }
        ScriptEditor.CaretPosition = ScriptEditor.Document.ContentEnd;
    }

    private static int InlineLength(Inline inline) => inline switch
    {
        Run run => run.Text.Length,
        InlineUIContainer { Child: Border { Child: TextBlock pill } } => pill.Text.Length,
        LineBreak => 1,
        _ => 0
    };

    private static TextPointer? GetPoint(TextPointer start, int offset)
    {
        var pointer = start;
        int remaining = offset;
        while (pointer != null)
        {
            if (pointer.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.Text)
            {
                int run = pointer.GetTextRunLength(LogicalDirection.Forward);
                if (run <= 0)
                {
                    pointer = pointer.GetNextContextPosition(LogicalDirection.Forward);
                    continue;
                }
                if (remaining <= run)
                    return pointer.GetPositionAtOffset(remaining);
                remaining -= run;
                pointer = pointer.GetPositionAtOffset(run);
            }
            else
            {
                pointer = pointer.GetNextContextPosition(LogicalDirection.Forward);
            }
        }
        return start.DocumentEnd;
    }

    private void PersistLayout()
    {
        _engine.NotifyLayout();
        _onChanged();
        RefreshLabels();
        RefreshTiles();
        RefreshVisibility();
        RefreshPreviews();
    }

    private void OnFontClick(object sender, RoutedEventArgs e)
    {
        if (_loading || sender is not Button { Tag: string design })
            return;
        _engine.Settings.FontDesign = design;
        PersistLayout();
    }

    private void OnFontSegmentChanged(object? sender, EventArgs e)
    {
        if (_loading || string.IsNullOrWhiteSpace(FontSegment.SelectedValue))
            return;
        _engine.Settings.FontDesign = FontSegment.SelectedValue;
        PersistLayout();
    }

    private void OnAlignClick(object sender, RoutedEventArgs e)
    {
        if (_loading || sender is not Button { Tag: string align })
            return;
        _engine.Settings.TextAlignment = align;
        PersistLayout();
    }

    private void OnAlignSegmentChanged(object? sender, EventArgs e)
    {
        if (_loading || string.IsNullOrWhiteSpace(AlignSegment.SelectedValue))
            return;
        _engine.Settings.TextAlignment = AlignSegment.SelectedValue;
        PersistLayout();
    }

    private void OnPosClick(object sender, RoutedEventArgs e)
    {
        if (_loading || sender is not Button { Tag: string pos })
            return;
        _engine.Settings.HorizontalAlignment = pos;
        PersistLayout();
    }

    private void OnPosSegmentChanged(object? sender, EventArgs e)
    {
        if (_loading || string.IsNullOrWhiteSpace(PosSegment.SelectedValue))
            return;
        _engine.Settings.HorizontalAlignment = PosSegment.SelectedValue;
        PersistLayout();
    }

    private void OnFontSize(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _engine.Settings.FontSize = FontSizeSlider.Value;
        PersistLayout();
    }

    private void OnLineSpacing(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _engine.Settings.LineSpacing = LineSpacingSlider.Value;
        PersistLayout();
    }

    private void OnThemeClick(object sender, RoutedEventArgs e)
    {
        if (_loading || sender is not Button { Tag: string theme })
            return;
        ApplyTheme(theme);
    }

    private void OnThemeSegmentChanged(object? sender, EventArgs e)
    {
        if (_loading || string.IsNullOrWhiteSpace(ThemeSegment.SelectedValue))
            return;
        ApplyTheme(ThemeSegment.SelectedValue);
    }

    private void ApplyTheme(string theme)
    {
        if (_engine.Settings.Theme == theme)
            return;
        _engine.Settings.Theme = theme;
        ApplyChrome(theme == "light");
        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        int dark = theme == "light" ? 0 : 1;
        Win32.DwmSetWindowAttribute(hwnd, Win32.DwmwaUseImmersiveDarkMode, ref dark, sizeof(int));
        ApplyPaperChrome(hwnd, theme == "light");
        PersistLayout();
    }

    private void ApplyPaperChrome(IntPtr hwnd, bool light)
    {
        var palette = light ? ThemePalette.Light : ThemePalette.Dark;
        int color = Win32.ColorRef(palette.Window.R, palette.Window.G, palette.Window.B);
        Win32.DwmSetWindowAttribute(hwnd, Win32.DwmwaBorderColor, ref color, sizeof(int));
        Win32.DwmSetWindowAttribute(hwnd, Win32.DwmwaCaptionColor, ref color, sizeof(int));
    }

    private void ApplyChrome(bool light)
    {
        _palette = light ? ThemePalette.Light : ThemePalette.Dark;
        SetBrush("WindowBrush", _palette.Window);
        SetBrush("SidebarBrush", _palette.Sidebar);
        SetBrush("CardBrush", _palette.Card);
        SetBrush("CardSurfaceBrush", _palette.Card);
        SetBrush("Surface.Base", _palette.Window);
        SetBrush("Surface.Canvas", _palette.Sidebar);
        SetBrush("Surface.Card", _palette.Card);
        SetBrush("Surface.Control", _palette.Control);
        SetBrush("Surface.Track", _palette.Track);
        SetBrush("SurfaceHoverBrush", _palette.SurfaceHover);
        SetBrush("SurfacePressBrush", _palette.SurfacePress);
        SetBrush("ElevatedBrush", _palette.Elevated);
        SetBrush("InputBrush", _palette.Input);
        SetBrush("TextBrush", _palette.Text);
        SetBrush("Text.Primary", _palette.Text);
        SetBrush("Text.Secondary", _palette.Secondary);
        SetBrush("Text.Muted", _palette.Tertiary);
        SetBrush("SecondaryBrush", _palette.Secondary);
        SetBrush("TertiaryBrush", _palette.Tertiary);
        SetBrush("HairlineBrush", _palette.Hairline);
        SetBrush("Border.Hairline", _palette.Hairline);
        SetBrush("Border.Strong", _palette.BorderControl);
        SetBrush("BorderControlBrush", _palette.BorderControl);
        SetBrush("AccentBrush", _palette.Accent);
        SetBrush("Accent.Tally", _palette.Accent);
        SetBrush("AccentSoftBrush", _palette.AccentSoft);
        SetBrush("Accent.TallyWash", _palette.AccentSoft);
        SetBrush("AccentOnSolidBrush", _palette.AccentOnSolid);
        SetBrush("ControlBrush", _palette.Control);
        SetBrush("TrackBrush", _palette.Track);
        SetBrush("SwitchOffBrush", _palette.SwitchOff);
        SetBrush("DoneBrush", _palette.Done);
        SetBrush("DoneTextBrush", _palette.DoneText);
        SetBrush("DangerBrush", _palette.Danger);
        SetBrush("DangerSoftBrush", _palette.DangerSoft);
        SetBrush("VoiceBrush", _palette.Voice);
        SetBrush("Studio.Paper", _palette.Window);
        SetBrush("Studio.Sidebar", _palette.Sidebar);
        SetBrush("Studio.Linen", _palette.Sidebar);
        SetBrush("Studio.Elevated", _palette.Elevated);
        SetBrush("Studio.SubtleFill", _palette.Input);
        SetBrush("Studio.Ink", _palette.Text);
        SetBrush("Studio.InkSecondary", _palette.Secondary);
        SetBrush("Studio.InkMuted", _palette.Tertiary);
        SetBrush("Studio.InkSoft", _palette.Secondary);
        SetBrush("Studio.InkMute", _palette.Tertiary);
        SetBrush("Studio.Hairline", _palette.Hairline);
        SetBrush("Studio.HairlineStrong", _palette.BorderControl);
        SetBrush("Studio.Divider", light ? Color.FromArgb(89, 23, 23, 25) : Color.FromArgb(89, 243, 242, 238));
        SetBrush("Studio.Accent", _palette.Accent);
        SetBrush("Studio.AccentSoft", _palette.AccentSoft);
        SetBrush("Studio.Danger", _palette.Danger);
        SetBrush("Studio.Input", _palette.Input);
        SetBrush("Studio.Hover", _palette.SurfaceHover);
        SetBrush("Semantic.Danger", _palette.Danger);
        SetBrush("ScrollThumbIdleBrush", light ? Color.FromArgb(61, 23, 23, 25) : Color.FromArgb(61, 243, 242, 238));
        SetBrush("ScrollThumbHoverBrush", light ? Color.FromArgb(122, 23, 23, 25) : Color.FromArgb(122, 243, 242, 238));
        SetBrush("Studio.AccentHover", _palette.AccentEnd);
        SetBrush("Studio.FocusRing", Color.FromArgb(64, _palette.Accent.R, _palette.Accent.G, _palette.Accent.B));
        SetBrush("Studio.SwatchRing", light ? Color.FromArgb(38, 23, 23, 25) : Color.FromArgb(38, 243, 242, 238));
        Background = new SolidColorBrush(_palette.Window);
        Foreground = new SolidColorBrush(_palette.Text);
        ScriptEditor.Foreground = new SolidColorBrush(_palette.Text);
        ScriptEditor.CaretBrush = new SolidColorBrush(_palette.Text);
        HighlightCues();
        PaintTheme(light);
        RefreshTiles();
        RefreshShortcutLabels();
        PaintDockButtons(_tab);
        FontSegment.RefreshTheme();
        AlignSegment.RefreshTheme();
        ThemeSegment.RefreshTheme();
        ModeSegment.RefreshTheme();
        PosSegment.RefreshTheme();
    }

    private void SetBrush(string key, Color color)
    {
        var brush = new SolidColorBrush(color);
        Resources[key] = brush;
        Application.Current.Resources[key] = brush;
    }

    private void PaintTheme(bool light)
    {
        ThemeDark.Background = light ? Brushes.Transparent : new SolidColorBrush(_palette.Card);
        ThemeLight.Background = light ? new SolidColorBrush(_palette.Card) : Brushes.Transparent;
        ThemeDark.Foreground = new SolidColorBrush(light ? _palette.Secondary : _palette.Text);
        ThemeLight.Foreground = new SolidColorBrush(light ? _palette.Text : _palette.Secondary);
        ThemeDark.BorderBrush = light ? Brushes.Transparent : new SolidColorBrush(_palette.Hairline);
        ThemeLight.BorderBrush = light ? new SolidColorBrush(_palette.Hairline) : Brushes.Transparent;
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_capturingShortcut != null)
        {
            CaptureShortcut(e);
            return;
        }

        if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
        {
            e.Handled = true;
            SelectTab("script", animate: false);
            ScriptSearch.Focus();
            ScriptSearch.SelectAll();
            return;
        }

        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            if (_engine.IsCountingDown)
            {
                _engine.CancelCountdown(fromKeyboard: true);
                return;
            }
            Close();
            return;
        }

        if (Keyboard.Modifiers != ModifierKeys.None)
            return;
        if (e.OriginalSource is TextBox or RichTextBox)
            return;

        if (_engine.Settings.BeatMode && e.Key is Key.Space or Key.Down or Key.Right)
        {
            e.Handled = true;
            _engine.AdvanceBeat(1);
            return;
        }
        if (_engine.Settings.BeatMode && e.Key is Key.Up or Key.Left)
        {
            e.Handled = true;
            _engine.AdvanceBeat(-1);
            return;
        }

        if (e.Key == Key.Space)
        {
            e.Handled = true;
            _engine.EnsureOverlayVisible();
            _engine.TogglePlay(fromKeyboard: true);
        }
        else if (e.Key == Key.R)
        {
            e.Handled = true;
            OnReset(this, new RoutedEventArgs());
        }
        else if (e.Key == Key.H)
        {
            e.Handled = true;
            _engine.SetOverlayVisible(!_engine.IsOverlayVisible, animate: true);
        }
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => OnDone(this, e);

    private void OnMinimizeClick(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnMaximizeClick(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void OnRailToggle(object sender, RoutedEventArgs e)
    {
        bool open = SidebarColumn.Width.Value > 0;
        AnimateRail(!open);
    }

    private void AnimateRail(bool open)
    {
        _railSpring ??= new Sotto.Helpers.SpringAnimator(v =>
        {
            SidebarShift.X = Math.Round(v - 230);
            if (v <= 0.5)
            {
                SidebarBorder.Visibility = Visibility.Collapsed;
                SidebarColumn.Width = new GridLength(0);
                ClampPopovers();
            }
        }, 420, 34);
        if (open)
        {
            SidebarBorder.Visibility = Visibility.Visible;
            SidebarColumn.Width = new GridLength(230);
            ClampPopovers();
        }
        _railSpring.AnimateTo(open ? 230 : 0);
    }

    private void OnStylePopover(object sender, RoutedEventArgs e) =>
        SelectTab(StylePopover.Visibility == Visibility.Visible ? "script" : "appearance");

    private void OnPositionPopover(object sender, RoutedEventArgs e) =>
        SelectTab(PositionPopover.Visibility == Visibility.Visible ? "script" : "layout");

    private void OnVoicePopover(object sender, RoutedEventArgs e) =>
        SelectTab(VoicePopover.Visibility == Visibility.Visible ? "script" : "voice");

    private void OnClosePopover(object sender, RoutedEventArgs e) => SelectTab("script");

    private void OnScriptMenu(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.ContextMenu == null)
            return;
        button.ContextMenu.PlacementTarget = button;
        button.ContextMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
        button.ContextMenu.IsOpen = true;
    }

    private void ShowPopover(Border popover, ScaleTransform scale, TranslateTransform shift, bool open, bool animate)
    {
        if (open)
        {
            popover.Visibility = Visibility.Visible;
            if (!animate || !SystemParameters.ClientAreaAnimation)
            {
                popover.Opacity = 1;
                scale.ScaleX = 1;
                scale.ScaleY = 1;
                shift.Y = 0;
                return;
            }
            popover.Opacity = 0;
            scale.ScaleX = 0.96;
            scale.ScaleY = 0.96;
            shift.Y = 10;
            var spring = new Sotto.Helpers.SpringAnimator(v =>
            {
                popover.Opacity = v;
                scale.ScaleX = 0.96 + 0.04 * v;
                scale.ScaleY = 0.96 + 0.04 * v;
                shift.Y = 10 * (1 - v);
            }, 440, 32);
            spring.Snap(0);
            spring.AnimateTo(1);
            return;
        }

        if (popover.Visibility != Visibility.Visible)
            return;
        if (!animate || !SystemParameters.ClientAreaAnimation)
        {
            popover.Visibility = Visibility.Collapsed;
            return;
        }
        var close = new Sotto.Helpers.SpringAnimator(v =>
        {
            popover.Opacity = 1 - v;
            scale.ScaleX = 1 - 0.04 * v;
            scale.ScaleY = 1 - 0.04 * v;
            shift.Y = 10 * v;
            if (v >= 0.99)
                popover.Visibility = Visibility.Collapsed;
        }, 440, 32);
        close.Snap(0);
        close.AnimateTo(1);
    }

    private void PaintDockButtons(string tab)
    {
        PaintDockButton(StyleDockButton, tab == "appearance");
        PaintDockButton(PositionDockButton, tab == "layout");
        PaintDockButton(VoiceDockButton, tab is "voice" or "behavior" or "shortcuts");
        _openPopover = tab;
    }

    private void PaintDockButton(Button button, bool active)
    {
        button.Background = active ? new SolidColorBrush(_palette.AccentSoft) : Brushes.Transparent;
        button.Foreground = new SolidColorBrush(active ? _palette.Accent : _palette.Text);
    }

    private void AnimateOpen()
    {
        Shell.Opacity = 1;
    }

    private void OnFadeToggle(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _engine.Settings.EnableTopFade = TopFadeCheck.IsChecked == true;
        _engine.Settings.EnableBottomFade = BottomFadeCheck.IsChecked == true;
        PersistLayout();
    }

    private void OnTopFadeHeight(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _engine.Settings.TopFadeHeight = TopFadeSlider.Value;
        PersistLayout();
    }

    private void OnBottomFadeHeight(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _engine.Settings.BottomFadeHeight = BottomFadeSlider.Value;
        PersistLayout();
    }

    private void OnWidth(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _engine.Settings.Width = WidthSlider.Value;
        PersistLayout();
    }

    private void OnHeight(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _engine.Settings.Height = HeightSlider.Value;
        PersistLayout();
    }

    private void OnScreenChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || ScreenBox.SelectedIndex < 0) return;
        _engine.Settings.SelectedScreenIndex = ScreenBox.SelectedIndex;
        var displays = Win32.EnumerateDisplays();
        if (ScreenBox.SelectedIndex >= 0 && ScreenBox.SelectedIndex < displays.Count)
            _engine.Settings.SelectedScreenId = displays[ScreenBox.SelectedIndex].Id;
        PersistLayout();
    }

    private void RefreshSpeedChrome()
    {
        FooterSpeedLabel.Text = $"{(int)_engine.Settings.Speed} pt/s";
    }

    private void ApplyStudioTips()
    {
        bool visible = _engine.IsOverlayVisible;
        bool busy = _engine.IsPlaying || _engine.IsCountingDown || _engine.IsListening;
        SottoTips.Attach(PlayButton, busy ? "Pause" : "Play", busy ? "Pause playback or cancel the countdown." : "Show the overlay and start the countdown.", "Space");
        SottoTips.Attach(ResetButton, "Reset", "Stop playback and return the script to the beginning.", "R");
        SottoTips.Attach(ShowHideButton, visible ? "Hide" : "Show", visible ? "Hide the overlay, including the idle pill." : "Restore the overlay on top.", "H");
        SottoTips.Attach(SpeedDownButton, "Slow down", "Scroll speed. Click − / + or use the scroll wheel.");
        SottoTips.Attach(SpeedUpButton, "Speed up", "Scroll speed. Click − / + or use the scroll wheel.");
        SottoTips.Attach(FooterSpeedLabel, "Scroll speed", "Current scroll speed in points per second.");
        SottoTips.Attach(StyleDockButton, "Style", "Typeface, theme, Beat mode, and edge fades.");
        SottoTips.Attach(PositionDockButton, "Position", "Dock or float the overlay, size, and monitor.");
        SottoTips.Attach(VoiceDockButton, "Voice & More", "Microphone, countdown, privacy, and shortcuts.");
        SottoTips.Attach(RailToggle, "Scripts", "Show or hide the script library.");
        SottoTips.Attach(NewScriptButton, "New script", "Create a blank script in the library.");
        SottoTips.Attach(CompactNewScriptButton, "New script", "Create a blank script in the library.");
        SottoTips.Attach(ClipboardScriptButton, "Paste as quick script", "Load the clipboard into Quick Scratchpad.", "Ctrl+Shift+V");
        SottoTips.Attach(DeleteScriptButton, "Script actions", "Rename, import, export, or delete this script.");
        SottoTips.Attach(DurationButton, "Target time", "Set a target duration and auto-fit the scroll speed.");
        SottoTips.Attach(StyleCloseButton, "Close", "Close the Style popover.");
        SottoTips.Attach(PositionCloseButton, "Close", "Close the Position popover.");
        SottoTips.Attach(VoiceCloseButton, "Close", "Close Voice & More.");
        SottoTips.Attach(MinButton, "Minimize", "Minimize the studio.");
        SottoTips.Attach(MaxButton, "Maximize", "Maximize or restore the studio.");
        SottoTips.Attach(CloseButton, "Close", "Close the studio. The overlay stays available from the tray.");
        SottoTips.Attach(AutoFitButton, "Auto-fit speed", "Set scroll speed so the script finishes in the target time.");
        SottoTips.Attach(ColorTheme, "Theme", "Use the current theme text color.");
        SottoTips.Attach(ColorWhite, "White", "Use white script text.");
        SottoTips.Attach(ColorBlack, "Black", "Use black script text.");
        SottoTips.Attach(ColorGreen, "Green", "Use green script text.");
        SottoTips.Attach(ColorCyan, "Cyan", "Use cyan script text.");
        SottoTips.Attach(ColorYellow, "Yellow", "Use yellow script text.");
        SottoTips.Attach(ColorMagenta, "Magenta", "Use magenta script text.");
        SottoTips.Attach(ShortcutPlayBtn, "Play or pause", "Press a new shortcut chord.");
        SottoTips.Attach(ShortcutHideBtn, "Show or hide", "Press a new shortcut chord.");
        SottoTips.Attach(ShortcutSlowerBtn, "Slow down", "Press a new shortcut chord.");
        SottoTips.Attach(ShortcutFasterBtn, "Speed up", "Press a new shortcut chord.");
        SottoTips.Attach(ShortcutUpBtn, "Scroll up", "Press a new shortcut chord.");
        SottoTips.Attach(ShortcutDownBtn, "Scroll down", "Press a new shortcut chord.");
        SottoTips.Attach(ShortcutNextBtn, "Next section", "Press a new shortcut chord.");
        SottoTips.Attach(ShortcutPreviousBtn, "Previous section", "Press a new shortcut chord.");
        SottoTips.Attach(ShortcutQuickBtn, "Paste as quick script", "Press a new shortcut chord.");
    }

    private void RefreshShowHideChrome()
    {
        bool visible = _engine.IsOverlayVisible;
        ShowHideLabel.Text = visible ? "Hide" : "Show";
        ShowHideGlyph.Data = Geometry.Parse(visible
            ? "M1,5 C2.5,2.2 4.3,1.4 6,1.4 C7.7,1.4 9.5,2.2 11,5 C9.5,7.8 7.7,8.6 6,8.6 C4.3,8.6 2.5,7.8 1,5 Z M6,3.6 A1.4,1.4 0 1 0 6.01,3.6 Z"
            : "M1,5 C2.5,2.2 4.3,1.4 6,1.4 C7.7,1.4 9.5,2.2 11,5 C9.5,7.8 7.7,8.6 6,8.6 C4.3,8.6 2.5,7.8 1,5 Z M2.2,1.6 L9.8,8.4");
        ShowHideButton.Background = visible ? Brushes.Transparent : new SolidColorBrush(_palette.AccentSoft);
        ShowHideLabel.Foreground = new SolidColorBrush(visible ? _palette.Text : _palette.Accent);
        ShowHideGlyph.Stroke = new SolidColorBrush(visible ? _palette.Text : _palette.Accent);
    }

    private void OnPreviewHostSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (sender is not Border host || host.ActualWidth < 1 || host.ActualHeight < 1)
            return;
        host.Clip = new RectangleGeometry(new Rect(0, 0, host.ActualWidth, host.ActualHeight), 12, 12);
        ConstrainPreviewWidth();
    }

    private void ConstrainPreviewWidth()
    {
        if (AppearancePreview == null || AppearancePreviewHost == null || AppearancePreviewHost.ActualWidth < 1)
            return;
        double width = AppearancePreviewHost.ActualWidth
            - AppearancePreviewHost.Padding.Left
            - AppearancePreviewHost.Padding.Right
            - AppearancePreviewHost.BorderThickness.Left
            - AppearancePreviewHost.BorderThickness.Right;
        AppearancePreview.MaxWidth = Math.Max(80, width);
        AppearancePreview.Width = AppearancePreview.MaxWidth;
    }

    private void OnSpeedDown(object sender, RoutedEventArgs e)
    {
        _engine.DecreaseSpeed();
        _onChanged();
        RefreshSpeedChrome();
    }

    private void OnSpeedUp(object sender, RoutedEventArgs e)
    {
        _engine.IncreaseSpeed();
        _onChanged();
        RefreshSpeedChrome();
    }

    private void OnBehaviorToggle(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _engine.Settings.PauseOnHover = HoverPauseCheck.IsChecked == true;
        _engine.Settings.HonorPauseCues = PauseCueCheck.IsChecked == true;
        _engine.Settings.ShowHoverControls = HoverControlsCheck.IsChecked == true;
        _engine.Settings.ShowProgressBar = ProgressCheck.IsChecked == true;
        _engine.Settings.HideFromScreenRecording = CaptureCheck.IsChecked == true;
        PersistLayout();
        ApplyCaptureAffinity();
    }

    private void OnVoiceToggle(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        bool want = VoiceCheck.IsChecked == true;
        if (want)
            SetMicStatus(null);
        _setVoice(want);
        _loading = true;
        VoiceCheck.IsChecked = _engine.Settings.VoiceActivation;
        _loading = false;
        RefreshVisibility();
        PlayButton.IsEnabled = true;
        _onChanged();
    }

    private void OnThreshold(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _engine.Settings.AudioThreshold = ThresholdSlider.Value;
        _engine.Notify();
        _onChanged();
        RefreshLabels();
    }

    private void OnShortcutsToggle(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _engine.Settings.EnableGlobalKeyboardShortcuts = ShortcutsCheck.IsChecked == true;
        _setShortcuts(_engine.Settings.EnableGlobalKeyboardShortcuts);
        RefreshVisibility();
        RefreshLabels();
        _onChanged();
    }

    private void OnIncrement(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _engine.Settings.SpeedIncrement = IncrementSlider.Value;
        _onChanged();
        RefreshLabels();
    }

    private void OnScrollAmount(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _engine.Settings.ManualScrollAmount = ScrollAmountSlider.Value;
        _onChanged();
        RefreshLabels();
    }

    private void OnPlay(object sender, RoutedEventArgs e)
    {
        _engine.EnsureOverlayVisible();
        _engine.TogglePlay(fromKeyboard: false);
    }

    private void OnReset(object sender, RoutedEventArgs e)
    {
        if (ConfirmWindow.Ask(this, "Reset position", "This stops playback and returns the script to the beginning.", "Reset", _engine.Settings.Theme == "light"))
            _engine.Reset();
    }

    private void OnShowHide(object sender, RoutedEventArgs e) => _engine.SetOverlayVisible(!_engine.IsOverlayVisible, animate: true);

    private void OnDone(object sender, RoutedEventArgs e)
    {
        if (!SystemParameters.ClientAreaAnimation)
        {
            Close();
            return;
        }
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(120)) { EasingFunction = ease };
        fade.Completed += (_, _) => Close();
        Shell.BeginAnimation(OpacityProperty, fade);
    }

    private void OnOpenMicSettings(object sender, RoutedEventArgs e)
    {
        Process.Start(new ProcessStartInfo("ms-settings:privacy-microphone") { UseShellExecute = true });
    }

    private void RefreshScriptList()
    {
        _engine.Settings.EnsureLibrary();
        string keep = _engine.Settings.ActiveScriptId;
        ScriptList.Items.Clear();
        foreach (var script in _engine.Settings.Scripts)
        {
            if (_scriptFilter.Length > 0 &&
                script.Name.IndexOf(_scriptFilter, StringComparison.OrdinalIgnoreCase) < 0 &&
                script.Body.IndexOf(_scriptFilter, StringComparison.OrdinalIgnoreCase) < 0)
                continue;
            var item = new ListBoxItem { Content = script.Name, Tag = script.Id };
            ScriptList.Items.Add(item);
            if (!_engine.Settings.UsingQuickScratchpad && script.Id == keep)
                ScriptList.SelectedItem = item;
        }
    }

    private void RefreshWordCount()
    {
        int words = ScriptSections.WordCount(_engine.Settings.Script);
        int cues = ScriptSections.Parse(_engine.Settings.Script).Count;
        WordCountLabel.Text = words + " words · " + cues + (cues == 1 ? " cue" : " cues");
        DurationLabel.Text = ScriptSections.ReadTimeLabel(words);
        SottoTips.Attach(DurationButton, "Target time", "Set a target duration and auto-fit the scroll speed.");
        if (ScriptTitleLabel != null)
            ScriptTitleLabel.Text = _engine.Settings.UsingQuickScratchpad ? "Quick Scratchpad" : _engine.Settings.ActiveScript().Name;
    }

    private void RefreshSections()
    {
        SectionJumpList.Children.Clear();
        var sections = ScriptSections.Parse(_engine.Settings.Script);
        if (sections.Count == 0)
        {
            CueCard.Visibility = Visibility.Collapsed;
            _cueSignature = "";
            return;
        }

        CueCard.Visibility = Visibility.Visible;
        int current = ScriptSections.CurrentIndex(
            sections,
            index => Sotto.Overlay.ScriptLayout.OffsetForIndex(_engine.Settings, index),
            _engine.Offset);
        CueCountLabel.Text = "";
        _cueSignature = _engine.Settings.Script + "|" + current + "|" + _engine.Settings.Theme;

        for (int i = 0; i < sections.Count; i++)
        {
            var captured = sections[i];
            bool active = i == current;
            var button = new Button
            {
                Style = (Style)FindResource("CueRowButton"),
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0)
            };
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            var dot = new System.Windows.Shapes.Ellipse
            {
                Width = 5,
                Height = 5,
                Margin = new Thickness(0, 0, 7, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Fill = new SolidColorBrush(active ? _palette.Accent : _palette.Hairline)
            };
            var copy = new TextBlock
            {
                Text = captured.Title,
                FontSize = 12,
                FontWeight = active ? FontWeights.Medium : FontWeights.Normal,
                Foreground = new SolidColorBrush(active ? _palette.Accent : _palette.Tertiary),
                TextTrimming = TextTrimming.CharacterEllipsis,
                VerticalAlignment = VerticalAlignment.Center
            };
            if (!string.IsNullOrWhiteSpace(captured.Preview))
                SottoTips.Attach(button, captured.Title, captured.Preview);
            row.Children.Add(dot);
            row.Children.Add(copy);
            button.Content = row;
            button.Margin = new Thickness(0, 0, 0, 2);
            button.Click += (_, _) =>
            {
                _engine.JumpTo(Sotto.Overlay.ScriptLayout.OffsetForIndex(_engine.Settings, captured.StartIndex));
            };
            SectionJumpList.Children.Add(button);
        }

        if (current >= 0 && current < SectionJumpList.Children.Count)
        {
            Dispatcher.BeginInvoke(() =>
            {
                if (current < SectionJumpList.Children.Count && SectionJumpList.Children[current] is FrameworkElement row)
                    row.BringIntoView();
            }, DispatcherPriority.Loaded);
        }
    }

    private void RefreshCueHighlight()
    {
        var sections = ScriptSections.Parse(_engine.Settings.Script);
        int current = sections.Count == 0
            ? 0
            : ScriptSections.CurrentIndex(
                sections,
                index => Sotto.Overlay.ScriptLayout.OffsetForIndex(_engine.Settings, index),
                _engine.Offset);
        string signature = _engine.Settings.Script + "|" + current + "|" + _engine.Settings.Theme;
        if (signature != _cueSignature)
            RefreshSections();
    }

    private void FillMics()
    {
        MicBox.Items.Clear();
        var inputs = AudioDevices.ListInputs();
        MicBox.Items.Add(new ComboBoxItem { Content = "Default microphone", Tag = "" });
        foreach (var input in inputs)
            MicBox.Items.Add(new ComboBoxItem { Content = input.Name, Tag = input.Id });
        string want = _engine.Settings.MicrophoneId ?? "";
        int index = 0;
        for (int i = 0; i < MicBox.Items.Count; i++)
        {
            if (MicBox.Items[i] is ComboBoxItem item && (item.Tag as string) == want)
                index = i;
        }
        MicBox.SelectedIndex = index;
        _engine.ActiveInputName = AudioDevices.NameFor(_engine.Settings.MicrophoneId);
        if (inputs.Count == 0 && _engine.MicrophoneError == null)
            SetMicStatus("No active microphone detected by Windows.");
        else if (inputs.Count > 0 && _engine.Settings.VoiceActivation)
            SetMicStatus(null);
    }

    private void RefreshShortcutLabels()
    {
        var map = _engine.Settings.Shortcuts;
        PaintShortcutButton(ShortcutPlayBtn, ShortcutPlayLabel, "play", map.Play.Display());
        PaintShortcutButton(ShortcutHideBtn, ShortcutHideLabel, "hide", map.Hide.Display());
        PaintShortcutButton(ShortcutSlowerBtn, ShortcutSlowerLabel, "slower", map.Slower.Display());
        PaintShortcutButton(ShortcutFasterBtn, ShortcutFasterLabel, "faster", map.Faster.Display());
        PaintShortcutButton(ShortcutUpBtn, ShortcutUpLabel, "up", map.Up.Display());
        PaintShortcutButton(ShortcutDownBtn, ShortcutDownLabel, "down", map.Down.Display());
        PaintShortcutButton(ShortcutNextBtn, ShortcutNextLabel, "next", map.NextSection.Display());
        PaintShortcutButton(ShortcutPreviousBtn, ShortcutPreviousLabel, "previous", map.PreviousSection.Display());
        PaintShortcutButton(ShortcutQuickBtn, ShortcutQuickLabel, "quick", map.QuickScript.Display());
        ShortcutCaptureHint.Text = _capturingShortcut == null ? "" : "Press the new shortcut. Escape cancels.";
    }

    private void PaintShortcutButton(Button button, TextBlock label, string action, string text)
    {
        bool active = _capturingShortcut == action;
        label.Text = active ? "Press keys…" : text;
        button.Background = new SolidColorBrush(active ? _palette.AccentSoft : _palette.Input);
        button.BorderBrush = new SolidColorBrush(active ? _palette.Accent : _palette.BorderControl);
        button.Foreground = new SolidColorBrush(active ? _palette.Accent : _palette.Text);
    }

    private void OnScriptSearch(object sender, TextChangedEventArgs e)
    {
        _scriptFilter = ScriptSearch.Text.Trim();
        ScriptSearchPlaceholder.Visibility = string.IsNullOrEmpty(ScriptSearch.Text) ? Visibility.Visible : Visibility.Collapsed;
        RefreshScriptList();
    }

    private void OnScriptSelected(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || ScriptList.SelectedItem is not ListBoxItem { Tag: string id })
            return;
        if (id == _engine.Settings.ActiveScriptId && !_engine.Settings.UsingQuickScratchpad)
            return;
        _engine.SelectScript(id);
        _loading = true;
        SetEditorText(_engine.Settings.Script);
        _loading = false;
        RefreshWordCount();
        RefreshSections();
        _onChanged();
    }

    private void OnClipboardScript(object sender, RoutedEventArgs e)
    {
        string text = "";
        try
        {
            if (Clipboard.ContainsText())
                text = Clipboard.GetText();
        }
        catch
        {
            return;
        }
        if (string.IsNullOrWhiteSpace(text))
            return;
        _engine.LoadQuickScratchpad(text);
        _loading = true;
        SetEditorText(_engine.Settings.Script);
        _loading = false;
        RefreshScriptList();
        RefreshWordCount();
        RefreshSections();
        _onChanged();
    }

    private void OnDurationClick(object sender, RoutedEventArgs e)
    {
        bool open = TargetTimePopover.Visibility != Visibility.Visible;
        TargetTimePopover.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        if (open)
        {
            PlaceTargetTimePopover();
            double current = Math.Max(1, ScriptSections.ReadTimeSeconds(ScriptSections.WordCount(_engine.Settings.Script)));
            double shown = _engine.Settings.TargetSeconds > 0 ? _engine.Settings.TargetSeconds : current;
            TargetTimeBox.Text = ScriptSections.FormatClock(shown);
        }
    }

    private void PlaceTargetTimePopover()
    {
        Point origin = DurationButton.TransformToAncestor(this).Transform(new Point(0, DurationButton.ActualHeight + 8));
        double left = Math.Max(16, origin.X);
        double top = Math.Max(origin.Y, 228);
        if (left + TargetTimePopover.Width > ActualWidth - 16)
            left = Math.Max(16, ActualWidth - TargetTimePopover.Width - 16);
        TargetTimePopover.Margin = new Thickness(left, top, 0, 0);
    }

    private void OnAutoFitSpeed(object sender, RoutedEventArgs e)
    {
        if (!TryParseTarget(TargetTimeBox.Text, out double seconds))
            return;
        _engine.Settings.TargetSeconds = seconds;
        _engine.AutoFitSpeed(seconds);
        RefreshSpeedChrome();
        RefreshWordCount();
        TargetTimePopover.Visibility = Visibility.Collapsed;
        _onChanged();
    }

    private static bool TryParseTarget(string text, out double seconds)
    {
        seconds = 0;
        text = (text ?? "").Trim();
        if (text.Contains(':'))
        {
            var parts = text.Split(':');
            if (parts.Length != 2 || !int.TryParse(parts[0], out int minutes) || !int.TryParse(parts[1], out int secs))
                return false;
            seconds = minutes * 60 + secs;
            return seconds > 0;
        }
        return double.TryParse(text, out seconds) && seconds > 0;
    }

    private void OnModeSegmentChanged(object? sender, EventArgs e)
    {
        if (_loading || string.IsNullOrWhiteSpace(ModeSegment.SelectedValue))
            return;
        _engine.Settings.PromptMode = ModeSegment.SelectedValue;
        PersistLayout();
    }

    private void OnNewScript(object sender, RoutedEventArgs e)
    {
        var script = new ScriptDoc { Name = "Untitled", Body = "" };
        _engine.Settings.Scripts.Add(script);
        _engine.SelectScript(script.Id);
        _loading = true;
        SetEditorText("");
        _loading = false;
        RefreshScriptList();
        RefreshWordCount();
        RefreshSections();
        PersistLayout();
    }

    private void OnRenameScript(object sender, RoutedEventArgs e)
    {
        var current = _engine.Settings.ActiveScript();
        string? name = ConfirmWindow.AskName(this, "Rename script", "Choose a name for this script.", current.Name, _engine.Settings.Theme == "light");
        if (name == null)
            return;
        current.Name = name;
        RefreshScriptList();
        PersistLayout();
    }

    private void OnDeleteScript(object sender, RoutedEventArgs e)
    {
        if (_engine.Settings.Scripts.Count <= 1)
        {
            ConfirmWindow.Ask(this, "Keep one script", "The library needs at least one script.", "OK", _engine.Settings.Theme == "light");
            return;
        }

        var current = _engine.Settings.ActiveScript();
        if (!ConfirmWindow.Ask(this, "Delete script", "Delete \"" + current.Name + "\"? This cannot be undone.", "Delete", _engine.Settings.Theme == "light"))
            return;
        _engine.Settings.Scripts.Remove(current);
        _engine.Settings.ActiveScriptId = _engine.Settings.Scripts[0].Id;
        _engine.JumpTo(0);
        _engine.NotifyLayout();
        _loading = true;
        SetEditorText(_engine.Settings.Script);
        _loading = false;
        RefreshScriptList();
        RefreshWordCount();
        RefreshSections();
        PersistLayout();
    }

    private void OnImportScript(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = ScriptFiles.ImportFilter,
            Title = "Import script"
        };
        if (dialog.ShowDialog(this) != true)
            return;
        try
        {
            ImportPath(dialog.FileName);
        }
        catch (Exception ex)
        {
            ConfirmWindow.Ask(this, "Import failed", ex.Message, "OK", _engine.Settings.Theme == "light");
        }
    }

    private void ImportPath(string path)
    {
        string body = ScriptFiles.Read(path);
        var script = new ScriptDoc { Name = ScriptFiles.NameFromPath(path), Body = body };
        _engine.Settings.Scripts.Add(script);
        _engine.SelectScript(script.Id);
        _loading = true;
        SetEditorText(body);
        _loading = false;
        RefreshScriptList();
        RefreshWordCount();
        RefreshSections();
        PersistLayout();
    }

    private void OnExportScript(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Filter = "Markdown|*.md|Text|*.txt",
            FileName = _engine.Settings.ActiveScript().Name + ".md",
            Title = "Export script"
        };
        if (dialog.ShowDialog(this) != true)
            return;
        ScriptFiles.WriteText(dialog.FileName, _engine.Settings.Script);
    }

    private void OnMakerNavigate(object sender, RequestNavigateEventArgs e)
    {
        Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        e.Handled = true;
    }

    private void OnGlowToggle(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _engine.Settings.ShowSpeakingGlow = GlowCheck.IsChecked == true;
        _engine.Notify();
        _onChanged();
    }

    private void OnInsertDivider(object sender, RoutedEventArgs e) => InsertEditorLine("---");

    private void OnInsertHeading(object sender, RoutedEventArgs e) => InsertEditorLine("# Heading");

    private void InsertEditorLine(string line)
    {
        InsertPlainTextAtSelection((GetEditorText().Length == 0 ? "" : "\n") + line + "\n");
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        e.Effects = HasImportFiles(e) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void OnDropFiles(object sender, DragEventArgs e)
    {
        if (!HasImportFiles(e))
            return;
        var files = (string[])e.Data.GetData(DataFormats.FileDrop)!;
        foreach (var file in files.Where(ScriptFiles.IsSupported))
        {
            try
            {
                ImportPath(file);
            }
            catch (Exception ex)
            {
                ConfirmWindow.Ask(this, "Import failed", ex.Message, "OK", _engine.Settings.Theme == "light");
            }
        }
    }

    private static bool HasImportFiles(DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop))
            return false;
        return e.Data.GetData(DataFormats.FileDrop) is string[] files && files.Any(ScriptFiles.IsSupported);
    }

    private void OnColorClick(object sender, RoutedEventArgs e)
    {
        if (_loading || sender is not Button { Tag: string color })
            return;
        _engine.Settings.TextColor = color;
        PersistLayout();
    }

    private void OnFloatToggle(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _engine.Settings.PlacementMode = FloatCheck.IsChecked == true ? "floating" : "docked";
        PersistLayout();
    }

    private void OnCountdownToggle(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _engine.Settings.CountdownEnabled = CountdownCheck.IsChecked == true;
        if (_engine.Settings.CountdownEnabled)
            _engine.Settings.CountdownSeconds = Math.Max(1, (int)CountdownSlider.Value);
        PersistLayout();
    }

    private void OnCountdownSeconds(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _engine.Settings.CountdownSeconds = (int)CountdownSlider.Value;
        PersistLayout();
    }

    private void OnMicChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || MicBox.SelectedItem is not ComboBoxItem item)
            return;
        _engine.Settings.MicrophoneId = item.Tag as string ?? "";
        _engine.ActiveInputName = AudioDevices.NameFor(_engine.Settings.MicrophoneId);
        if (_engine.Settings.VoiceActivation)
            _setVoice(true);
        _onChanged();
    }

    private void OnShortcutClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string action })
            return;
        _capturingShortcut = action;
        RefreshShortcutLabels();
    }

    private void CaptureShortcut(KeyEventArgs e)
    {
        e.Handled = true;
        if (e.Key == Key.Escape)
        {
            _capturingShortcut = null;
            RefreshShortcutLabels();
            return;
        }

        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift or Key.LeftAlt or Key.RightAlt or Key.LWin or Key.RWin)
            return;

        string? name = HotkeyHost.KeyName(key);
        if (name == null || _capturingShortcut == null)
            return;

        var chord = new ShortcutChord
        {
            Control = Keyboard.Modifiers.HasFlag(ModifierKeys.Control),
            Shift = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift),
            Alt = Keyboard.Modifiers.HasFlag(ModifierKeys.Alt),
            Win = Keyboard.Modifiers.HasFlag(ModifierKeys.Windows),
            Key = name
        };
        if (!chord.Control && !chord.Shift && !chord.Alt && !chord.Win)
            return;

        foreach (var pair in _engine.Settings.Shortcuts.All())
        {
            if (pair.Action != _capturingShortcut && pair.Chord.SameAs(chord))
            {
                ShortcutCaptureHint.Text = "That shortcut is already used.";
                return;
            }
        }

        _engine.Settings.Shortcuts[_capturingShortcut] = chord;
        _capturingShortcut = null;
        if (_engine.Settings.EnableGlobalKeyboardShortcuts)
            _setShortcuts(true);
        RefreshShortcutLabels();
        RefreshLabels();
        _onChanged();
    }

    private void RefreshPreviews()
    {
        if (AppearancePreview == null || LayoutOverlayPreview == null)
            return;

        var settings = _engine.Settings;
        AppearancePreview.FontFamily = ScriptLayout.ResolveFont(settings.FontDesign);
        AppearancePreview.FontSize = Math.Max(11, Math.Min(22, settings.FontSize));
        AppearancePreview.LineHeight = Math.Max(AppearancePreview.FontSize + 3, AppearancePreview.FontSize * 1.2);
        AppearancePreview.TextAlignment = ScriptLayout.ResolveAlign(settings.TextAlignment);
        AppearancePreview.Foreground = new SolidColorBrush(ScriptLayout.ResolveTextColor(settings));
        var previewLines = settings.Script.Replace("\r\n", "\n").Split('\n')
            .Select(l => l.Trim())
            .Where(l => l.Length > 0 && !l.StartsWith('#'))
            .Take(3)
            .ToArray();
        AppearancePreview.TextWrapping = TextWrapping.Wrap;
        AppearancePreview.TextTrimming = TextTrimming.None;
        AppearancePreview.Text = previewLines.Length == 0 ? "Preview" : previewLines[0];
        ConstrainPreviewWidth();
        if (LayoutOverlayPreviewText != null)
        {
            LayoutOverlayPreviewText.Text = "Welcome";
            LayoutOverlayPreviewText.FontFamily = ScriptLayout.ResolveFont(settings.FontDesign);
            LayoutOverlayPreviewText.Foreground = new SolidColorBrush(ScriptLayout.ResolveTextColor(settings));
        }

        var fadeColor = Color.FromRgb(12, 12, 14);
        AppearancePreviewTopFade.Visibility = settings.EnableTopFade ? Visibility.Visible : Visibility.Collapsed;
        AppearancePreviewBottomFade.Visibility = settings.EnableBottomFade ? Visibility.Visible : Visibility.Collapsed;
        AppearancePreviewTopFade.Fill = new LinearGradientBrush(fadeColor, Color.FromArgb(0, fadeColor.R, fadeColor.G, fadeColor.B), 90);
        AppearancePreviewBottomFade.Fill = new LinearGradientBrush(Color.FromArgb(0, fadeColor.R, fadeColor.G, fadeColor.B), fadeColor, 90);
        var previewMask = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
        previewMask.GradientStops.Add(new GradientStop(Color.FromArgb(180, 255, 255, 255), 0));
        previewMask.GradientStops.Add(new GradientStop(Colors.White, 0.12));
        previewMask.GradientStops.Add(new GradientStop(Colors.White, 0.88));
        previewMask.GradientStops.Add(new GradientStop(Color.FromArgb(180, 255, 255, 255), 1));
        AppearancePreview.OpacityMask = previewMask;

        double hostW = Math.Max(80, LayoutPreviewHost.ActualWidth);
        double hostH = Math.Max(60, LayoutPreviewHost.ActualHeight);
        double scale = Math.Min(hostW / 640.0, hostH / 360.0);
        LayoutOverlayPreview.Width = Math.Max(28, settings.Width * scale);
        LayoutOverlayPreview.Height = Math.Max(18, settings.Height * scale);
        if (settings.Floating)
        {
            LayoutOverlayPreview.HorizontalAlignment = HorizontalAlignment.Center;
            LayoutOverlayPreview.VerticalAlignment = VerticalAlignment.Center;
            LayoutOverlayPreview.Margin = new Thickness(0);
        }
        else
        {
            LayoutOverlayPreview.VerticalAlignment = VerticalAlignment.Top;
            LayoutOverlayPreview.HorizontalAlignment = settings.HorizontalAlignment switch
            {
                "left" => HorizontalAlignment.Left,
                "right" => HorizontalAlignment.Right,
                _ => HorizontalAlignment.Center
            };
            LayoutOverlayPreview.Margin = new Thickness(8, 14, 8, 0);
        }
        if (LayoutOverlayPreviewText != null)
            LayoutOverlayPreviewText.Visibility = LayoutOverlayPreview.Width >= 56 && LayoutOverlayPreview.Height >= 24
                ? Visibility.Visible
                : Visibility.Collapsed;
    }
}

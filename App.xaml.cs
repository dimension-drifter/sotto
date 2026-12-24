using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using Sotto.Model;
using Sotto.Native;
using Sotto.Overlay;
using Sotto.Helpers;
using Sotto.Services;
using Sotto.Settings;
using Forms = System.Windows.Forms;

namespace Sotto;

public partial class App : Application
{
    private Mutex? _mutex;
    private PrompterEngine? _engine;
    private SettingsStore? _store;
    private OverlayWindow? _overlay;
    private SettingsWindow? _settings;
    private HotkeyHost? _hotkeys;
    private WasapiCapture? _mic;
    private AudioDeviceWatch? _audioWatch;
    private Forms.NotifyIcon? _tray;
    private readonly DispatcherTimer _captureWatch = new() { Interval = TimeSpan.FromSeconds(3) };
    private int _dwmPid;
    private bool _voiceRecovering;
    private readonly DispatcherTimer _saveTimer = new() { Interval = TimeSpan.FromMilliseconds(300) };
    private bool _trayPlaying;
    private bool _trayVisible = true;
    private bool _trayVoice;
    private bool _trayReady;
    private string _trayTheme = "";

    protected override void OnStartup(StartupEventArgs e)
    {
        _mutex = new Mutex(true, "Sotto.SingleInstance", out bool created);
        if (!created)
        {
            Shutdown();
            return;
        }

        base.OnStartup(e);

        _store = new SettingsStore();
        var settings = _store.Load();
        _engine = new PrompterEngine(settings);
        _engine.ActiveInputName = AudioDevices.NameFor(settings.MicrophoneId);
        _hotkeys = new HotkeyHost();
        _hotkeys.Pressed += OnHotkey;
        _mic = new WasapiCapture();
        _mic.LevelChanged += OnMicLevel;
        _mic.Failed += failure => Dispatcher.BeginInvoke(() =>
        {
            if (_engine?.Settings.VoiceActivation != true)
                return;
            _engine.SetVoiceActivation(true, false, failure);
            QueueSave();
        });
        _mic.DeviceLost += () => Dispatcher.BeginInvoke(RecoverVoice);
        _audioWatch = new AudioDeviceWatch();
        _audioWatch.Changed += () => Dispatcher.BeginInvoke(() =>
        {
            _settings?.RefreshMicrophones();
            RecoverVoice();
        });
        _dwmPid = FindDwmPid();
        _captureWatch.Tick += (_, _) => WatchCapture();
        _captureWatch.Start();

        SottoTips.Register();
        _overlay = new OverlayWindow(_engine, OpenSettings, QueueSave);
        _overlay.Show();

        _engine.Changed += OnEngineChanged;
        _engine.Changed += SyncVisibility;
        _engine.LayoutChanged += QueueSave;
        _saveTimer.Tick += (_, _) =>
        {
            _saveTimer.Stop();
            _store.Save(_engine.Settings);
        };

        BuildTray();

        if (settings.VoiceActivation)
            SetVoice(true);
        if (settings.EnableGlobalKeyboardShortcuts)
            _hotkeys.Register(settings.Shortcuts);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _saveTimer.Stop();
        if (_engine != null && _store != null)
            _store.Save(_engine.Settings);
        _captureWatch.Stop();
        _audioWatch?.Dispose();
        _mic?.Dispose();
        _hotkeys?.Dispose();
        if (_tray != null)
        {
            _tray.Visible = false;
            _tray.Dispose();
        }
        _mutex?.ReleaseMutex();
        _mutex?.Dispose();
        base.OnExit(e);
    }

    private void OnEngineChanged()
    {
        if (_engine == null || _overlay == null)
            return;

        UpdateTrayText();
    }

    private bool _lastVisible = true;

    private void SyncVisibility()
    {
        if (_engine == null || _overlay == null)
            return;
        if (_engine.IsOverlayVisible == _lastVisible)
            return;
        _lastVisible = _engine.IsOverlayVisible;
        _overlay.ApplyVisibility(_engine.AnimateNextVisibility);
    }

    private void QueueSave()
    {
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    private void OnMicLevel(float rms)
    {
        Dispatcher.BeginInvoke(() => _engine?.ApplyVoiceLevel(rms));
    }

    private bool SetVoice(bool enabled)
    {
        if (_engine == null || _mic == null)
            return false;

        _mic.Stop();
        if (!enabled)
        {
            _engine.SetVoiceActivation(false, true);
            return true;
        }

        _engine.ActiveInputName = AudioDevices.NameFor(_engine.Settings.MicrophoneId);
        var result = _mic.TryStart(_engine.Settings.MicrophoneId);
        if (result.Succeeded)
        {
            if (!string.IsNullOrWhiteSpace(result.DeviceName))
                _engine.ActiveInputName = result.DeviceName;
            _engine.SetVoiceActivation(true, true);
            return true;
        }

        _mic.Stop();
        _engine.ActiveInputName = "";
        _engine.SetVoiceActivation(true, false, result.Failure);
        return false;
    }

    private void RecoverVoice()
    {
        if (_voiceRecovering || _engine?.Settings.VoiceActivation != true || _mic == null)
            return;
        _voiceRecovering = true;
        try
        {
            _mic.Stop();
            _engine.ActiveInputName = AudioDevices.NameFor(_engine.Settings.MicrophoneId);
            var result = _mic.TryStart(_engine.Settings.MicrophoneId);
            if (result.Succeeded)
            {
                if (!string.IsNullOrWhiteSpace(result.DeviceName))
                    _engine.ActiveInputName = result.DeviceName;
                _engine.SetVoiceActivation(true, true);
                return;
            }

            if (result.Failure?.Kind is CaptureFailureKind.NoDevice or CaptureFailureKind.DeviceInvalidated)
            {
                _engine.SetVoiceActivation(true, true);
                _engine.ReportNoMicrophone();
            }
            else
            {
                _engine.ActiveInputName = "";
                _engine.SetVoiceActivation(true, false, result.Failure);
                QueueSave();
            }
        }
        finally
        {
            _voiceRecovering = false;
        }
    }

    private void WatchCapture()
    {
        int pid = FindDwmPid();
        if (pid == 0 || pid == _dwmPid)
            return;
        _dwmPid = pid;
        if (_engine?.Settings.HideFromScreenRecording != true)
            return;
        _overlay?.CycleCaptureAffinity();
        _settings?.CycleCaptureAffinity();
    }

    private static int FindDwmPid()
    {
        try
        {
            var procs = Process.GetProcessesByName("dwm");
            int pid = procs.Length > 0 ? procs[0].Id : 0;
            foreach (var proc in procs)
                proc.Dispose();
            return pid;
        }
        catch
        {
            return 0;
        }
    }

    private void SetShortcuts(bool enabled)
    {
        if (_hotkeys == null || _engine == null)
            return;
        if (enabled)
            _hotkeys.Register(_engine.Settings.Shortcuts);
        else
            _hotkeys.UnregisterAll();
    }

    private string HotkeyStatus()
    {
        if (_hotkeys == null || _engine?.Settings.EnableGlobalKeyboardShortcuts != true)
            return "";
        if (_hotkeys.FailedIds.Count == 0)
            return "All eight shortcuts are registered.";
        return "Some shortcuts could not be registered because another app already owns them.";
    }

    private void OnHotkey(int id)
    {
        if (_engine == null)
            return;
        Dispatcher.BeginInvoke(() =>
        {
            switch (id)
            {
                case HotkeyHost.PlayId:
                    _engine.EnsureOverlayVisible();
                    _engine.TogglePlay(fromKeyboard: true);
                    break;
                case HotkeyHost.HideId:
                    _engine.ToggleVisible(animate: false);
                    break;
                case HotkeyHost.SlowerId:
                    _engine.DecreaseSpeed();
                    QueueSave();
                    break;
                case HotkeyHost.FasterId:
                    _engine.IncreaseSpeed();
                    QueueSave();
                    break;
                case HotkeyHost.UpId:
                    _engine.ScrollUp();
                    break;
                case HotkeyHost.DownId:
                    _engine.ScrollDown();
                    break;
                case HotkeyHost.NextSectionId:
                    _engine.JumpSection(1, index => Overlay.ScriptLayout.OffsetForIndex(_engine.Settings, index));
                    break;
                case HotkeyHost.PreviousSectionId:
                    _engine.JumpSection(-1, index => Overlay.ScriptLayout.OffsetForIndex(_engine.Settings, index));
                    break;
                case HotkeyHost.QuickScriptId:
                    LoadQuickFromClipboard();
                    break;
            }
        });
    }

    private void LoadQuickFromClipboard()
    {
        if (_engine == null)
            return;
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
        QueueSave();
    }

    private void OpenSettings()
    {
        if (_engine == null)
            return;
        if (_settings == null)
        {
            _settings = new SettingsWindow(_engine, QueueSave, SetVoice, SetShortcuts, HotkeyStatus);
            _settings.Closed += (_, _) =>
            {
                _settings = null;
                _overlay?.KeepTopmost();
            };
            _overlay?.KeepTopmost();
            _settings.Show();
            _settings.ApplyCaptureAffinity();
        }
        else
        {
            _settings.Activate();
        }
    }

    private void BuildTray()
    {
        _tray = new Forms.NotifyIcon
        {
            Visible = true,
            Text = "Sotto",
            Icon = LoadTrayIcon()
        };
        _tray.MouseUp += (_, args) =>
        {
            if (args.Button == Forms.MouseButtons.Left)
                OpenSettings();
        };
        UpdateTrayText();
        _tray.ContextMenuStrip = BuildMenu();
    }

    private Forms.ContextMenuStrip BuildMenu()
    {
        var menu = new Forms.ContextMenuStrip
        {
            ShowImageMargin = true,
            Font = new System.Drawing.Font("Segoe UI", 9f)
        };
        ApplyMenuTheme(menu);
        menu.Opening += (_, _) => FillMenu(menu);
        menu.Opened += (_, _) =>
        {
            if (_engine == null || !menu.IsHandleCreated)
                return;
            CaptureAffinity.Apply(menu.Handle, _engine.Settings.HideFromScreenRecording);
        };
        FillMenu(menu);
        return menu;
    }

    private void ApplyMenuTheme(Forms.ContextMenuStrip menu)
    {
        bool light = _engine?.Settings.Theme == "light";
        var back = light ? System.Drawing.Color.FromArgb(242, 240, 234) : System.Drawing.Color.FromArgb(22, 22, 20);
        var text = light ? System.Drawing.Color.FromArgb(28, 27, 24) : System.Drawing.Color.FromArgb(242, 241, 236);
        menu.Renderer = new QuietMenuRenderer(light);
        menu.BackColor = back;
        menu.ForeColor = text;
        _menuImages.Clear();
    }

    private void FillMenu(Forms.ContextMenuStrip menu)
    {
        menu.Items.Clear();
        if (_engine == null)
            return;

        ApplyMenuTheme(menu);
        bool light = _engine.Settings.Theme == "light";
        var text = light ? System.Drawing.Color.FromArgb(28, 27, 24) : System.Drawing.Color.FromArgb(242, 241, 236);

        menu.Items.Add(MenuItem(_engine.IsOverlayVisible ? "Hide overlay" : "Show overlay", MenuGlyph.Eye, text, (_, _) => _engine.ToggleVisible()));
        menu.Items.Add(new Forms.ToolStripSeparator());
        bool busy = _engine.IsPlaying || _engine.IsCountingDown || _engine.IsListening;
        string playLabel = busy ? "Pause" : "Play";
        var play = MenuItem(playLabel, busy ? MenuGlyph.Pause : MenuGlyph.Play, text, (_, _) =>
        {
            _engine.EnsureOverlayVisible();
            _engine.TogglePlay();
        });
        menu.Items.Add(play);
        menu.Items.Add(MenuItem("Reset to start", MenuGlyph.Reset, text, (_, _) => ConfirmReset()));
        menu.Items.Add(MenuItem("Speed up", MenuGlyph.Plus, text, (_, _) => _engine.IncreaseSpeed()));
        menu.Items.Add(MenuItem("Speed down", MenuGlyph.Minus, text, (_, _) => _engine.DecreaseSpeed()));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(MenuItem("Settings…", MenuGlyph.Gear, text, (_, _) => OpenSettings()));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(MenuItem("Exit", MenuGlyph.Close, text, (_, _) => Shutdown()));
    }

    private void ConfirmReset()
    {
        if (_engine == null)
            return;
        bool light = _engine.Settings.Theme == "light";
        if (ConfirmWindow.Ask(_settings, "Reset position", "This stops playback and returns the script to the beginning.", "Reset", light, _engine.Settings.HideFromScreenRecording))
            _engine.Reset();
    }

    private void UpdateTrayText()
    {
        if (_tray == null || _engine == null)
            return;
        _tray.Text = _engine.IsPlaying ? "Sotto, reading" : "Sotto";
        bool voice = _engine.Settings.VoiceActivation;
        bool busy = _engine.IsPlaying || _engine.IsCountingDown || _engine.IsListening;
        if (_trayReady && busy == _trayPlaying && _engine.IsOverlayVisible == _trayVisible && voice == _trayVoice && _engine.Settings.Theme == _trayTheme)
            return;
        _trayPlaying = busy;
        _trayVisible = _engine.IsOverlayVisible;
        _trayVoice = voice;
        _trayTheme = _engine.Settings.Theme;
        _trayReady = true;
        if (_tray.ContextMenuStrip != null)
            FillMenu(_tray.ContextMenuStrip);
    }

    private static void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch
        {
        }
    }

    private static System.Drawing.Icon LoadTrayIcon()
    {
        bool lightTaskbar = true;
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            var value = key?.GetValue("SystemUsesLightTheme");
            if (value is int i)
                lightTaskbar = i != 0;
        }
        catch
        {
        }

        var name = lightTaskbar ? "tray-dark.ico" : "tray-light.ico";
        var uri = new Uri($"pack://application:,,,/Assets/{name}");
        var stream = GetResourceStream(uri)?.Stream;
        return stream != null ? new System.Drawing.Icon(stream) : System.Drawing.SystemIcons.Application;
    }

    private Forms.ToolStripMenuItem MenuItem(string text, MenuGlyph glyph, System.Drawing.Color color, EventHandler click)
    {
        return new Forms.ToolStripMenuItem(text, MenuImage(glyph), click)
        {
            Padding = new Forms.Padding(4, 4, 8, 4),
            ForeColor = color
        };
    }

    private readonly Dictionary<MenuGlyph, System.Drawing.Image> _menuImages = new();

    private System.Drawing.Image MenuImage(MenuGlyph glyph)
    {
        if (_menuImages.TryGetValue(glyph, out var cached))
            return cached;

        bool light = _engine?.Settings.Theme == "light";
        var ink = light ? System.Drawing.Color.FromArgb(255, 28, 27, 24) : System.Drawing.Color.FromArgb(255, 242, 241, 236);
        var bmp = new System.Drawing.Bitmap(16, 16);
        using var g = System.Drawing.Graphics.FromImage(bmp);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.Clear(System.Drawing.Color.Transparent);
        using var pen = new System.Drawing.Pen(ink, 1.4f)
        {
            StartCap = System.Drawing.Drawing2D.LineCap.Round,
            EndCap = System.Drawing.Drawing2D.LineCap.Round
        };
        using var brush = new System.Drawing.SolidBrush(ink);

        switch (glyph)
        {
            case MenuGlyph.Eye:
                g.DrawEllipse(pen, 2, 5, 12, 6);
                g.FillEllipse(brush, 6.5f, 6.5f, 3, 3);
                break;
            case MenuGlyph.Play:
                g.FillPolygon(brush, new[] { new System.Drawing.Point(5, 3), new System.Drawing.Point(5, 13), new System.Drawing.Point(13, 8) });
                break;
            case MenuGlyph.Pause:
                g.FillRectangle(brush, 4, 3, 3, 10);
                g.FillRectangle(brush, 9, 3, 3, 10);
                break;
            case MenuGlyph.Reset:
                g.DrawArc(pen, 3, 3, 10, 10, 40, 280);
                g.FillPolygon(brush, new[] { new System.Drawing.Point(11, 2), new System.Drawing.Point(14, 6), new System.Drawing.Point(9, 6) });
                break;
            case MenuGlyph.Gear:
                g.DrawLine(pen, 2.5f, 5f, 13.5f, 5f);
                g.DrawLine(pen, 2.5f, 11f, 13.5f, 11f);
                g.FillEllipse(brush, 4.5f, 3.2f, 3.6f, 3.6f);
                g.FillEllipse(brush, 8.2f, 9.2f, 3.6f, 3.6f);
                break;
            case MenuGlyph.Mail:
                g.DrawRectangle(pen, 2, 4, 12, 8);
                g.DrawLine(pen, 2, 4, 8, 9);
                g.DrawLine(pen, 14, 4, 8, 9);
                break;
            case MenuGlyph.Link:
                g.DrawArc(pen, 2, 5, 7, 6, 40, 280);
                g.DrawArc(pen, 7, 5, 7, 6, 220, 280);
                break;
            case MenuGlyph.Close:
                g.DrawLine(pen, 4, 4, 12, 12);
                g.DrawLine(pen, 12, 4, 4, 12);
                break;
            case MenuGlyph.Plus:
                g.DrawLine(pen, 8, 3, 8, 13);
                g.DrawLine(pen, 3, 8, 13, 8);
                break;
            case MenuGlyph.Minus:
                g.DrawLine(pen, 3, 8, 13, 8);
                break;
        }

        _menuImages[glyph] = bmp;
        return bmp;
    }

    private sealed class QuietMenuRenderer : Forms.ToolStripProfessionalRenderer
    {
        private readonly bool _light;
        public QuietMenuRenderer(bool light) : base(new QuietMenuColors(light))
        {
            _light = light;
            RoundedEdges = false;
        }

        protected override void OnRenderToolStripBorder(Forms.ToolStripRenderEventArgs e)
        {
            var border = _light ? System.Drawing.Color.FromArgb(36, 28, 27, 24) : System.Drawing.Color.FromArgb(32, 255, 255, 255);
            using var pen = new System.Drawing.Pen(border);
            e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        }
    }

    private sealed class QuietMenuColors : Forms.ProfessionalColorTable
    {
        private readonly bool _light;
        public QuietMenuColors(bool light) => _light = light;
        private System.Drawing.Color Back => _light ? System.Drawing.Color.FromArgb(242, 240, 234) : System.Drawing.Color.FromArgb(22, 22, 20);
        private System.Drawing.Color Hover => _light ? System.Drawing.Color.FromArgb(226, 223, 216) : System.Drawing.Color.FromArgb(38, 38, 35);
        private System.Drawing.Color Line => _light ? System.Drawing.Color.FromArgb(36, 28, 27, 24) : System.Drawing.Color.FromArgb(32, 255, 255, 255);
        public override System.Drawing.Color MenuBorder => Line;
        public override System.Drawing.Color ToolStripDropDownBackground => Back;
        public override System.Drawing.Color ImageMarginGradientBegin => Back;
        public override System.Drawing.Color ImageMarginGradientMiddle => Back;
        public override System.Drawing.Color ImageMarginGradientEnd => Back;
        public override System.Drawing.Color MenuItemSelected => Hover;
        public override System.Drawing.Color MenuItemBorder => Hover;
        public override System.Drawing.Color SeparatorDark => Line;
        public override System.Drawing.Color SeparatorLight => Line;
    }

    private enum MenuGlyph
    {
        Eye,
        Play,
        Pause,
        Reset,
        Gear,
        Mail,
        Link,
        Close,
        Plus,
        Minus
    }
}

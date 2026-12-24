namespace Sotto.Model;

public sealed class AppSettings
{
    public const string DefaultScript =
        "Welcome. This overlay sits at the top of the screen so you can read while you look toward the camera.\n" +
        "\n" +
        "# Start\n" +
        "Start playback from the tray menu, the hover bar, or Settings.\n" +
        "The text moves up at the speed you choose.\n" +
        "[pause]\n" +
        "\n" +
        "# Controls\n" +
        "Hover over the window to pause and show the controls.\n" +
        "Use the wheel to nudge the script, or the back button to step up a few lines.\n" +
        "[smile]\n" +
        "Open Settings to edit this script and change the type, theme, and window size.\n" +
        "\n" +
        "# Notes\n" +
        "Annotations in brackets stay visible and do not trigger actions.\n" +
        "[gesture to screen]\n" +
        "Pick another display if you present on a second monitor.\n" +
        "Voice activation scrolls only while the microphone hears you.\n" +
        "[nod]\n" +
        "Global shortcuts stay off until you turn them on.\n" +
        "Hide from screen capture if you do not want the overlay in a recording.\n" +
        "[emphasize]\n" +
        "When the last line leaves the top, playback stops on its own.\n" +
        "Reset returns to the beginning.\n" +
        "Replace this sample with your own script.\n" +
        "Then start again.";

    public List<ScriptDoc> Scripts { get; set; } = new();
    public string ActiveScriptId { get; set; } = "";
    public double Speed { get; set; } = 12;
    public double FontSize { get; set; } = 12;
    public double LineSpacing { get; set; } = 8;
    public bool PauseOnHover { get; set; } = true;
    public double Width { get; set; } = 184;
    public double Height { get; set; } = 150;
    public bool VoiceActivation { get; set; }
    public double AudioThreshold { get; set; } = 0.01;
    public string FontDesign { get; set; } = "default";
    public int SelectedScreenIndex { get; set; }
    public bool EnableTopFade { get; set; } = true;
    public bool EnableBottomFade { get; set; } = true;
    public double TopFadeHeight { get; set; } = 40;
    public double BottomFadeHeight { get; set; } = 40;
    public bool ShowHoverControls { get; set; } = true;
    public bool HideFromScreenRecording { get; set; } = true;
    public string Theme { get; set; } = "light";
    public string HorizontalAlignment { get; set; } = "center";
    public string SelectedScreenId { get; set; } = "";
    public string TextAlignment { get; set; } = "center";
    public bool ShowProgressBar { get; set; } = true;
    public bool EnableGlobalKeyboardShortcuts { get; set; }
    public double SpeedIncrement { get; set; } = 2;
    public double ManualScrollAmount { get; set; } = 50;
    public string PlacementMode { get; set; } = "docked";
    public double? FloatLeft { get; set; }
    public double? FloatTop { get; set; }
    public string TextColor { get; set; } = "theme";
    public bool CountdownEnabled { get; set; } = true;
    public int CountdownSeconds { get; set; } = 3;
    public string MicrophoneId { get; set; } = "";
    public bool ShowSpeakingGlow { get; set; } = true;
    public bool HonorPauseCues { get; set; } = true;
    public string PromptMode { get; set; } = "scroll";
    public bool UsingQuickScratchpad { get; set; }
    public string QuickScratchpadBody { get; set; } = "";
    public double TargetSeconds { get; set; }
    public ShortcutMap Shortcuts { get; set; } = new();

    public bool BeatMode => PromptMode == "beat";

    public string Script
    {
        get => UsingQuickScratchpad ? QuickScratchpadBody : ActiveScript().Body;
        set
        {
            if (UsingQuickScratchpad)
                QuickScratchpadBody = NormalizeNewlines(value);
            else
                ActiveScript().Body = NormalizeNewlines(value);
        }
    }

    public bool Floating => PlacementMode == "floating";

    public AppSettings()
    {
        EnsureLibrary();
    }

    public ScriptDoc ActiveScript()
    {
        EnsureLibrary();
        return Scripts.First(s => s.Id == ActiveScriptId);
    }

    public void EnsureLibrary()
    {
        Scripts ??= new List<ScriptDoc>();
        if (Scripts.Count == 0)
        {
            var first = new ScriptDoc { Name = "Welcome", Body = DefaultScript };
            Scripts.Add(first);
            ActiveScriptId = first.Id;
        }

        foreach (var script in Scripts)
            script.Body = NormalizeNewlines(script.Body);

        if (Scripts.All(s => s.Id != ActiveScriptId))
            ActiveScriptId = Scripts[0].Id;

        Shortcuts ??= new ShortcutMap();
        if (CountdownSeconds < 1)
            CountdownSeconds = CountdownEnabled ? 3 : 1;
        if (CountdownSeconds > 10)
            CountdownSeconds = 10;
        if (PlacementMode is not "docked" and not "floating")
            PlacementMode = "docked";
        SelectedScreenId ??= "";
        if (TextColor is not ("theme" or "white" or "black" or "green" or "cyan" or "yellow" or "magenta"))
            TextColor = "theme";
        if (PromptMode is not "scroll" and not "beat")
            PromptMode = "scroll";
        QuickScratchpadBody = NormalizeNewlines(QuickScratchpadBody);
        if (TargetSeconds < 0)
            TargetSeconds = 0;
    }

    public AppSettings Clone()
    {
        var copy = (AppSettings)MemberwiseClone();
        copy.Scripts = Scripts.Select(s => s.Clone()).ToList();
        copy.Shortcuts = Shortcuts.Clone();
        return copy;
    }

    public static double NonZero(double value, double fallback) => value == 0 ? fallback : value;

    public static string NormalizeNewlines(string? text) =>
        (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n');
}

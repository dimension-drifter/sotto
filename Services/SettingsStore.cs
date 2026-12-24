using System.IO;
using System.Text.Json;
using Sotto.Model;

namespace Sotto.Services;

internal sealed class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly string _path;

    public SettingsStore()
    {
        var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var dir = Path.Combine(root, "Sotto");
        Directory.CreateDirectory(dir);
        _path = Path.Combine(dir, "settings.json");
    }

    public AppSettings Load()
    {
        var settings = new AppSettings();
        if (!File.Exists(_path))
            return settings;

        try
        {
            var loaded = JsonSerializer.Deserialize<SettingsDto>(File.ReadAllText(_path), JsonOptions);
            if (loaded == null)
                return settings;

            if (loaded.Scripts is { Count: > 0 })
            {
                settings.Scripts = loaded.Scripts
                    .Where(s => s != null)
                    .Select(s => new ScriptDoc
                    {
                        Id = string.IsNullOrWhiteSpace(s!.Id) ? Guid.NewGuid().ToString("N") : s.Id,
                        Name = string.IsNullOrWhiteSpace(s.Name) ? "Untitled" : s.Name,
                        Body = s.Body ?? ""
                    })
                    .ToList();
                settings.ActiveScriptId = loaded.ActiveScriptId ?? settings.Scripts[0].Id;
            }
            else if (loaded.Script != null)
            {
                settings.Scripts =
                [
                    new ScriptDoc { Name = "Welcome", Body = loaded.Script }
                ];
                settings.ActiveScriptId = settings.Scripts[0].Id;
            }

            settings.Speed = AppSettings.NonZero(loaded.Speed ?? 0, 12);
            settings.FontSize = AppSettings.NonZero(loaded.FontSize ?? 0, 12);
            settings.LineSpacing = loaded.LineSpacing ?? 8;
            settings.PauseOnHover = loaded.PauseOnHover ?? true;
            settings.Width = AppSettings.NonZero(loaded.Width ?? 0, 184);
            settings.Height = AppSettings.NonZero(loaded.Height ?? 0, 150);
            settings.VoiceActivation = loaded.VoiceActivation ?? false;
            settings.AudioThreshold = loaded.AudioThreshold ?? 0.01;
            settings.FontDesign = string.IsNullOrWhiteSpace(loaded.FontDesign) ? "default" : loaded.FontDesign;
            settings.SelectedScreenIndex = loaded.SelectedScreenIndex ?? 0;
            settings.SelectedScreenId = loaded.SelectedScreenId ?? "";
            settings.EnableTopFade = loaded.EnableTopFade ?? true;
            settings.EnableBottomFade = loaded.EnableBottomFade ?? true;
            settings.TopFadeHeight = AppSettings.NonZero(loaded.TopFadeHeight ?? 0, 40);
            settings.BottomFadeHeight = AppSettings.NonZero(loaded.BottomFadeHeight ?? 0, 40);
            settings.ShowHoverControls = loaded.ShowHoverControls ?? true;
            settings.HideFromScreenRecording = loaded.HideFromScreenRecording ?? true;
            settings.Theme = loaded.Theme is "light" or "dark" ? loaded.Theme : "light";
            settings.HorizontalAlignment = loaded.HorizontalAlignment is "left" or "right" or "center" ? loaded.HorizontalAlignment : "center";
            settings.TextAlignment = loaded.TextAlignment is "leading" or "trailing" or "center" ? loaded.TextAlignment : "center";
            settings.ShowProgressBar = loaded.ShowProgressBar ?? true;
            settings.EnableGlobalKeyboardShortcuts = loaded.EnableGlobalKeyboardShortcuts ?? false;
            settings.SpeedIncrement = AppSettings.NonZero(loaded.SpeedIncrement ?? 0, 2);
            settings.ManualScrollAmount = AppSettings.NonZero(loaded.ManualScrollAmount ?? 0, 50);
            settings.PlacementMode = loaded.PlacementMode is "floating" ? "floating" : "docked";
            settings.FloatLeft = loaded.FloatLeft;
            settings.FloatTop = loaded.FloatTop;
            settings.TextColor = loaded.TextColor ?? "theme";
            settings.CountdownSeconds = loaded.CountdownSeconds ?? 3;
            settings.CountdownEnabled = loaded.CountdownEnabled ?? settings.CountdownSeconds > 0;
            if (settings.CountdownSeconds <= 0)
            {
                settings.CountdownEnabled = false;
                settings.CountdownSeconds = 3;
            }
            settings.MicrophoneId = loaded.MicrophoneId ?? "";
            settings.ShowSpeakingGlow = loaded.ShowSpeakingGlow ?? true;
            settings.HonorPauseCues = loaded.HonorPauseCues ?? true;
            settings.PromptMode = loaded.PromptMode is "beat" ? "beat" : "scroll";
            settings.UsingQuickScratchpad = loaded.UsingQuickScratchpad ?? false;
            settings.QuickScratchpadBody = loaded.QuickScratchpadBody ?? "";
            settings.TargetSeconds = loaded.TargetSeconds ?? 0;
            if (loaded.Shortcuts != null)
                settings.Shortcuts = ReadShortcuts(loaded.Shortcuts);
            settings.EnsureLibrary();
            return settings;
        }
        catch
        {
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        settings.EnsureLibrary();
        var dto = new SettingsDto
        {
            Script = settings.Script,
            Scripts = settings.Scripts.Select(s => new ScriptDto { Id = s.Id, Name = s.Name, Body = s.Body }).ToList(),
            ActiveScriptId = settings.ActiveScriptId,
            Speed = settings.Speed,
            FontSize = settings.FontSize,
            LineSpacing = settings.LineSpacing,
            PauseOnHover = settings.PauseOnHover,
            Width = settings.Width,
            Height = settings.Height,
            VoiceActivation = settings.VoiceActivation,
            AudioThreshold = settings.AudioThreshold,
            FontDesign = settings.FontDesign,
            SelectedScreenIndex = settings.SelectedScreenIndex,
            SelectedScreenId = settings.SelectedScreenId,
            EnableTopFade = settings.EnableTopFade,
            EnableBottomFade = settings.EnableBottomFade,
            TopFadeHeight = settings.TopFadeHeight,
            BottomFadeHeight = settings.BottomFadeHeight,
            ShowHoverControls = settings.ShowHoverControls,
            HideFromScreenRecording = settings.HideFromScreenRecording,
            Theme = settings.Theme,
            HorizontalAlignment = settings.HorizontalAlignment,
            TextAlignment = settings.TextAlignment,
            ShowProgressBar = settings.ShowProgressBar,
            EnableGlobalKeyboardShortcuts = settings.EnableGlobalKeyboardShortcuts,
            SpeedIncrement = settings.SpeedIncrement,
            ManualScrollAmount = settings.ManualScrollAmount,
            PlacementMode = settings.PlacementMode,
            FloatLeft = settings.FloatLeft,
            FloatTop = settings.FloatTop,
            TextColor = settings.TextColor,
            CountdownEnabled = settings.CountdownEnabled,
            CountdownSeconds = settings.CountdownSeconds,
            MicrophoneId = settings.MicrophoneId,
            ShowSpeakingGlow = settings.ShowSpeakingGlow,
            HonorPauseCues = settings.HonorPauseCues,
            PromptMode = settings.PromptMode,
            UsingQuickScratchpad = settings.UsingQuickScratchpad,
            QuickScratchpadBody = settings.QuickScratchpadBody,
            TargetSeconds = settings.TargetSeconds,
            Shortcuts = WriteShortcuts(settings.Shortcuts)
        };
        var json = JsonSerializer.Serialize(dto, JsonOptions);
        var temp = _path + ".tmp";
        File.WriteAllText(temp, json);
        File.Copy(temp, _path, true);
        File.Delete(temp);
    }

    private static ShortcutMap ReadShortcuts(ShortcutMapDto dto)
    {
        var map = new ShortcutMap();
        map.Play = ReadChord(dto.Play, map.Play);
        map.Hide = ReadChord(dto.Hide, map.Hide);
        map.Slower = ReadChord(dto.Slower, map.Slower);
        map.Faster = ReadChord(dto.Faster, map.Faster);
        map.Up = ReadChord(dto.Up, map.Up);
        map.Down = ReadChord(dto.Down, map.Down);
        map.NextSection = ReadChord(dto.NextSection, map.NextSection);
        map.PreviousSection = ReadChord(dto.PreviousSection, map.PreviousSection);
        map.QuickScript = ReadChord(dto.QuickScript, map.QuickScript);
        return map;
    }

    private static ShortcutChord ReadChord(ShortcutChordDto? dto, ShortcutChord fallback)
    {
        if (dto == null || string.IsNullOrWhiteSpace(dto.Key))
            return fallback.Clone();
        return new ShortcutChord
        {
            Control = dto.Control ?? false,
            Shift = dto.Shift ?? false,
            Alt = dto.Alt ?? false,
            Win = dto.Win ?? false,
            Key = dto.Key
        };
    }

    private static ShortcutMapDto WriteShortcuts(ShortcutMap map) => new()
    {
        Play = WriteChord(map.Play),
        Hide = WriteChord(map.Hide),
        Slower = WriteChord(map.Slower),
        Faster = WriteChord(map.Faster),
        Up = WriteChord(map.Up),
        Down = WriteChord(map.Down),
        NextSection = WriteChord(map.NextSection),
        PreviousSection = WriteChord(map.PreviousSection),
        QuickScript = WriteChord(map.QuickScript)
    };

    private static ShortcutChordDto WriteChord(ShortcutChord chord) => new()
    {
        Control = chord.Control,
        Shift = chord.Shift,
        Alt = chord.Alt,
        Win = chord.Win,
        Key = chord.Key
    };

    private sealed class SettingsDto
    {
        public string? Script { get; set; }
        public List<ScriptDto>? Scripts { get; set; }
        public string? ActiveScriptId { get; set; }
        public double? Speed { get; set; }
        public double? FontSize { get; set; }
        public double? LineSpacing { get; set; }
        public bool? PauseOnHover { get; set; }
        public double? Width { get; set; }
        public double? Height { get; set; }
        public bool? VoiceActivation { get; set; }
        public double? AudioThreshold { get; set; }
        public string? FontDesign { get; set; }
        public int? SelectedScreenIndex { get; set; }
        public string? SelectedScreenId { get; set; }
        public bool? EnableTopFade { get; set; }
        public bool? EnableBottomFade { get; set; }
        public double? TopFadeHeight { get; set; }
        public double? BottomFadeHeight { get; set; }
        public bool? ShowHoverControls { get; set; }
        public bool? HideFromScreenRecording { get; set; }
        public string? Theme { get; set; }
        public string? HorizontalAlignment { get; set; }
        public string? TextAlignment { get; set; }
        public bool? ShowProgressBar { get; set; }
        public bool? EnableGlobalKeyboardShortcuts { get; set; }
        public double? SpeedIncrement { get; set; }
        public double? ManualScrollAmount { get; set; }
        public string? PlacementMode { get; set; }
        public double? FloatLeft { get; set; }
        public double? FloatTop { get; set; }
        public string? TextColor { get; set; }
        public bool? CountdownEnabled { get; set; }
        public int? CountdownSeconds { get; set; }
        public string? MicrophoneId { get; set; }
        public bool? ShowSpeakingGlow { get; set; }
        public bool? HonorPauseCues { get; set; }
        public string? PromptMode { get; set; }
        public bool? UsingQuickScratchpad { get; set; }
        public string? QuickScratchpadBody { get; set; }
        public double? TargetSeconds { get; set; }
        public ShortcutMapDto? Shortcuts { get; set; }
    }

    private sealed class ScriptDto
    {
        public string? Id { get; set; }
        public string? Name { get; set; }
        public string? Body { get; set; }
    }

    private sealed class ShortcutMapDto
    {
        public ShortcutChordDto? Play { get; set; }
        public ShortcutChordDto? Hide { get; set; }
        public ShortcutChordDto? Slower { get; set; }
        public ShortcutChordDto? Faster { get; set; }
        public ShortcutChordDto? Up { get; set; }
        public ShortcutChordDto? Down { get; set; }
        public ShortcutChordDto? NextSection { get; set; }
        public ShortcutChordDto? PreviousSection { get; set; }
        public ShortcutChordDto? QuickScript { get; set; }
    }

    private sealed class ShortcutChordDto
    {
        public bool? Control { get; set; }
        public bool? Shift { get; set; }
        public bool? Alt { get; set; }
        public bool? Win { get; set; }
        public string? Key { get; set; }
    }
}

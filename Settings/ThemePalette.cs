using System.Windows.Media;

namespace Sotto.Settings;

internal sealed class ThemePalette
{
    public required Color Window { get; init; }
    public required Color Sidebar { get; init; }
    public required Color Card { get; init; }
    public required Color CardTop { get; init; }
    public required Color SurfaceHover { get; init; }
    public required Color SurfacePress { get; init; }
    public required Color Elevated { get; init; }
    public required Color Input { get; init; }
    public required Color Text { get; init; }
    public required Color Secondary { get; init; }
    public required Color Tertiary { get; init; }
    public required Color Disabled { get; init; }
    public required Color Hairline { get; init; }
    public required Color BorderControl { get; init; }
    public required Color Accent { get; init; }
    public required Color AccentEnd { get; init; }
    public required Color AccentSoft { get; init; }
    public required Color AccentOnSolid { get; init; }
    public required Color Control { get; init; }
    public required Color Track { get; init; }
    public required Color SwitchOff { get; init; }
    public required Color Done { get; init; }
    public required Color DoneText { get; init; }
    public required Color Voice { get; init; }
    public required Color Danger { get; init; }
    public required Color DangerSoft { get; init; }
    public required Color Overlay { get; init; }
    public required Color OverlayTop { get; init; }

    public static ThemePalette Light { get; } = new()
    {
        Window = Color.FromRgb(244, 239, 230),
        Sidebar = Color.FromRgb(232, 224, 210),
        Card = Color.FromRgb(232, 224, 210),
        CardTop = Color.FromRgb(232, 224, 210),
        SurfaceHover = Color.FromRgb(221, 212, 196),
        SurfacePress = Color.FromRgb(210, 200, 182),
        Elevated = Color.FromRgb(232, 224, 210),
        Input = Color.FromRgb(239, 232, 220),
        Text = Color.FromRgb(42, 36, 28),
        Secondary = Color.FromRgb(92, 83, 72),
        Tertiary = Color.FromRgb(138, 127, 114),
        Disabled = Color.FromRgb(168, 156, 142),
        Hairline = Color.FromArgb(36, 42, 36, 28),
        BorderControl = Color.FromArgb(61, 42, 36, 28),
        Accent = Color.FromRgb(163, 59, 43),
        AccentEnd = Color.FromRgb(163, 59, 43),
        AccentSoft = Color.FromArgb(34, 163, 59, 43),
        AccentOnSolid = Color.FromRgb(244, 239, 230),
        Control = Color.FromRgb(221, 212, 196),
        Track = Color.FromRgb(239, 232, 220),
        SwitchOff = Color.FromRgb(201, 187, 168),
        Done = Color.FromRgb(42, 36, 28),
        DoneText = Color.FromRgb(244, 239, 230),
        Voice = Color.FromRgb(163, 59, 43),
        Danger = Color.FromRgb(163, 59, 43),
        DangerSoft = Color.FromArgb(34, 163, 59, 43),
        Overlay = Color.FromRgb(22, 19, 16),
        OverlayTop = Color.FromRgb(30, 25, 20)
    };

    public static ThemePalette Dark { get; } = new()
    {
        Window = Color.FromRgb(28, 24, 20),
        Sidebar = Color.FromRgb(38, 33, 28),
        Card = Color.FromRgb(38, 33, 28),
        CardTop = Color.FromRgb(38, 33, 28),
        SurfaceHover = Color.FromRgb(50, 44, 38),
        SurfacePress = Color.FromRgb(60, 52, 44),
        Elevated = Color.FromRgb(38, 33, 28),
        Input = Color.FromRgb(22, 19, 16),
        Text = Color.FromRgb(243, 235, 221),
        Secondary = Color.FromRgb(196, 184, 166),
        Tertiary = Color.FromRgb(143, 132, 118),
        Disabled = Color.FromRgb(110, 100, 88),
        Hairline = Color.FromArgb(40, 243, 235, 221),
        BorderControl = Color.FromArgb(64, 243, 235, 221),
        Accent = Color.FromRgb(208, 106, 78),
        AccentEnd = Color.FromRgb(208, 106, 78),
        AccentSoft = Color.FromArgb(51, 208, 106, 78),
        AccentOnSolid = Color.FromRgb(28, 24, 20),
        Control = Color.FromRgb(50, 44, 38),
        Track = Color.FromRgb(22, 19, 16),
        SwitchOff = Color.FromRgb(90, 80, 70),
        Done = Color.FromRgb(50, 44, 38),
        DoneText = Color.FromRgb(243, 235, 221),
        Voice = Color.FromRgb(208, 106, 78),
        Danger = Color.FromRgb(208, 106, 78),
        DangerSoft = Color.FromArgb(51, 208, 106, 78),
        Overlay = Color.FromRgb(22, 19, 16),
        OverlayTop = Color.FromRgb(30, 25, 20)
    };
}

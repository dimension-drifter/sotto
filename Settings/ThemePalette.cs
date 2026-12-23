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
        Window = Color.FromRgb(250, 249, 245),
        Sidebar = Color.FromRgb(242, 240, 232),
        Card = Color.FromRgb(255, 255, 255),
        CardTop = Color.FromRgb(255, 255, 255),
        SurfaceHover = Color.FromRgb(234, 231, 221),
        SurfacePress = Color.FromRgb(224, 220, 208),
        Elevated = Color.FromRgb(255, 255, 255),
        Input = Color.FromRgb(234, 231, 221),
        Text = Color.FromRgb(26, 25, 23),
        Secondary = Color.FromRgb(107, 104, 96),
        Tertiary = Color.FromRgb(155, 151, 141),
        Disabled = Color.FromRgb(155, 151, 141),
        Hairline = Color.FromArgb(20, 26, 25, 23),
        BorderControl = Color.FromArgb(41, 26, 25, 23),
        Accent = Color.FromRgb(3, 79, 70),
        AccentEnd = Color.FromRgb(3, 79, 70),
        AccentSoft = Color.FromArgb(22, 3, 79, 70),
        AccentOnSolid = Color.FromRgb(255, 255, 255),
        Control = Color.FromRgb(234, 231, 221),
        Track = Color.FromRgb(234, 231, 221),
        SwitchOff = Color.FromRgb(212, 208, 198),
        Done = Color.FromRgb(26, 25, 23),
        DoneText = Color.FromRgb(250, 249, 245),
        Voice = Color.FromRgb(3, 79, 70),
        Danger = Color.FromRgb(200, 62, 43),
        DangerSoft = Color.FromArgb(34, 200, 62, 43),
        Overlay = Color.FromRgb(13, 13, 12),
        OverlayTop = Color.FromRgb(13, 13, 12)
    };

    public static ThemePalette Dark { get; } = new()
    {
        Window = Color.FromRgb(26, 25, 23),
        Sidebar = Color.FromRgb(36, 34, 32),
        Card = Color.FromRgb(44, 42, 38),
        CardTop = Color.FromRgb(44, 42, 38),
        SurfaceHover = Color.FromRgb(50, 48, 43),
        SurfacePress = Color.FromRgb(58, 56, 50),
        Elevated = Color.FromRgb(44, 42, 38),
        Input = Color.FromRgb(50, 48, 43),
        Text = Color.FromRgb(246, 245, 240),
        Secondary = Color.FromRgb(184, 180, 170),
        Tertiary = Color.FromRgb(138, 134, 124),
        Disabled = Color.FromRgb(138, 134, 124),
        Hairline = Color.FromArgb(26, 246, 245, 240),
        BorderControl = Color.FromArgb(51, 246, 245, 240),
        Accent = Color.FromRgb(3, 79, 70),
        AccentEnd = Color.FromRgb(45, 212, 191),
        AccentSoft = Color.FromArgb(51, 3, 79, 70),
        AccentOnSolid = Color.FromRgb(255, 255, 255),
        Control = Color.FromRgb(50, 48, 43),
        Track = Color.FromRgb(50, 48, 43),
        SwitchOff = Color.FromRgb(74, 70, 64),
        Done = Color.FromRgb(246, 245, 240),
        DoneText = Color.FromRgb(26, 25, 23),
        Voice = Color.FromRgb(45, 212, 191),
        Danger = Color.FromRgb(200, 62, 43),
        DangerSoft = Color.FromArgb(51, 200, 62, 43),
        Overlay = Color.FromRgb(13, 13, 12),
        OverlayTop = Color.FromRgb(13, 13, 12)
    };
}

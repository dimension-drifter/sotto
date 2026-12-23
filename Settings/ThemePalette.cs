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
        Window = Color.FromRgb(246, 245, 241),
        Sidebar = Color.FromRgb(236, 234, 227),
        Card = Color.FromRgb(255, 255, 255),
        CardTop = Color.FromRgb(255, 255, 255),
        SurfaceHover = Color.FromArgb(13, 23, 23, 25),
        SurfacePress = Color.FromArgb(20, 23, 23, 25),
        Elevated = Color.FromRgb(255, 255, 255),
        Input = Color.FromRgb(229, 226, 217),
        Text = Color.FromRgb(23, 23, 25),
        Secondary = Color.FromRgb(99, 97, 92),
        Tertiary = Color.FromRgb(149, 146, 139),
        Disabled = Color.FromRgb(149, 146, 139),
        Hairline = Color.FromArgb(22, 23, 23, 25),
        BorderControl = Color.FromArgb(41, 23, 23, 25),
        Accent = Color.FromRgb(140, 39, 54),
        AccentEnd = Color.FromRgb(116, 30, 43),
        AccentSoft = Color.FromArgb(20, 140, 39, 54),
        AccentOnSolid = Color.FromRgb(255, 255, 255),
        Control = Color.FromRgb(229, 226, 217),
        Track = Color.FromRgb(229, 226, 217),
        SwitchOff = Color.FromRgb(212, 209, 200),
        Done = Color.FromRgb(23, 23, 25),
        DoneText = Color.FromRgb(246, 245, 241),
        Voice = Color.FromRgb(140, 39, 54),
        Danger = Color.FromRgb(185, 28, 28),
        DangerSoft = Color.FromArgb(34, 185, 28, 28),
        Overlay = Color.FromRgb(12, 12, 14),
        OverlayTop = Color.FromRgb(12, 12, 14)
    };

    public static ThemePalette Dark { get; } = new()
    {
        Window = Color.FromRgb(19, 19, 21),
        Sidebar = Color.FromRgb(14, 14, 16),
        Card = Color.FromRgb(28, 28, 32),
        CardTop = Color.FromRgb(28, 28, 32),
        SurfaceHover = Color.FromArgb(20, 243, 242, 238),
        SurfacePress = Color.FromArgb(31, 243, 242, 238),
        Elevated = Color.FromRgb(28, 28, 32),
        Input = Color.FromRgb(34, 34, 38),
        Text = Color.FromRgb(243, 242, 238),
        Secondary = Color.FromRgb(168, 166, 160),
        Tertiary = Color.FromRgb(122, 120, 114),
        Disabled = Color.FromRgb(122, 120, 114),
        Hairline = Color.FromArgb(22, 243, 242, 238),
        BorderControl = Color.FromArgb(41, 243, 242, 238),
        Accent = Color.FromRgb(196, 69, 88),
        AccentEnd = Color.FromRgb(212, 86, 104),
        AccentSoft = Color.FromArgb(51, 196, 69, 88),
        AccentOnSolid = Color.FromRgb(255, 255, 255),
        Control = Color.FromRgb(34, 34, 38),
        Track = Color.FromRgb(34, 34, 38),
        SwitchOff = Color.FromRgb(58, 58, 64),
        Done = Color.FromRgb(243, 242, 238),
        DoneText = Color.FromRgb(19, 19, 21),
        Voice = Color.FromRgb(196, 69, 88),
        Danger = Color.FromRgb(232, 90, 90),
        DangerSoft = Color.FromArgb(51, 232, 90, 90),
        Overlay = Color.FromRgb(12, 12, 14),
        OverlayTop = Color.FromRgb(12, 12, 14)
    };
}

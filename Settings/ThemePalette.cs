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
        Window = Color.FromRgb(245, 245, 242),
        Sidebar = Color.FromRgb(238, 238, 234),
        Card = Color.FromRgb(255, 255, 255),
        CardTop = Color.FromRgb(255, 255, 255),
        SurfaceHover = Color.FromRgb(232, 231, 226),
        SurfacePress = Color.FromRgb(223, 222, 216),
        Elevated = Color.FromRgb(255, 255, 255),
        Input = Color.FromRgb(236, 236, 232),
        Text = Color.FromRgb(20, 22, 26),
        Secondary = Color.FromRgb(82, 88, 100),
        Tertiary = Color.FromRgb(120, 126, 138),
        Disabled = Color.FromRgb(164, 169, 178),
        Hairline = Color.FromArgb(18, 20, 22, 26),
        BorderControl = Color.FromArgb(34, 20, 22, 26),
        Accent = Color.FromRgb(200, 75, 43),
        AccentEnd = Color.FromRgb(224, 104, 68),
        AccentSoft = Color.FromArgb(24, 200, 75, 43),
        AccentOnSolid = Color.FromRgb(255, 255, 255),
        Control = Color.FromRgb(255, 255, 255),
        Track = Color.FromRgb(218, 218, 213),
        SwitchOff = Color.FromRgb(196, 196, 190),
        Done = Color.FromRgb(20, 22, 26),
        DoneText = Color.FromRgb(250, 250, 248),
        Voice = Color.FromRgb(30, 142, 90),
        Danger = Color.FromRgb(196, 52, 45),
        DangerSoft = Color.FromArgb(24, 196, 52, 45),
        Overlay = Color.FromRgb(249, 249, 246),
        OverlayTop = Color.FromRgb(255, 255, 253)
    };

    public static ThemePalette Dark { get; } = new()
    {
        Window = Color.FromRgb(14, 16, 20),
        Sidebar = Color.FromRgb(11, 13, 16),
        Card = Color.FromRgb(20, 23, 28),
        CardTop = Color.FromRgb(24, 28, 34),
        SurfaceHover = Color.FromRgb(29, 33, 40),
        SurfacePress = Color.FromRgb(36, 41, 50),
        Elevated = Color.FromRgb(24, 28, 34),
        Input = Color.FromRgb(11, 13, 16),
        Text = Color.FromRgb(242, 244, 247),
        Secondary = Color.FromRgb(154, 162, 175),
        Tertiary = Color.FromRgb(107, 114, 128),
        Disabled = Color.FromRgb(75, 82, 94),
        Hairline = Color.FromArgb(18, 255, 255, 255),
        BorderControl = Color.FromArgb(30, 255, 255, 255),
        Accent = Color.FromRgb(232, 106, 74),
        AccentEnd = Color.FromRgb(242, 138, 96),
        AccentSoft = Color.FromArgb(32, 232, 106, 74),
        AccentOnSolid = Color.FromRgb(255, 255, 255),
        Control = Color.FromRgb(20, 23, 28),
        Track = Color.FromRgb(40, 45, 54),
        SwitchOff = Color.FromRgb(52, 58, 69),
        Done = Color.FromRgb(242, 244, 247),
        DoneText = Color.FromRgb(14, 16, 20),
        Voice = Color.FromRgb(76, 195, 138),
        Danger = Color.FromRgb(232, 93, 86),
        DangerSoft = Color.FromArgb(34, 232, 93, 86),
        Overlay = Color.FromRgb(9, 10, 12),
        OverlayTop = Color.FromRgb(14, 16, 20)
    };
}

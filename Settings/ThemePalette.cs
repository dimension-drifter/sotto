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
        Window = Color.FromRgb(244, 247, 250),
        Sidebar = Color.FromRgb(236, 241, 246),
        Card = Color.FromRgb(255, 255, 255),
        CardTop = Color.FromRgb(255, 255, 255),
        SurfaceHover = Color.FromRgb(228, 235, 242),
        SurfacePress = Color.FromRgb(216, 226, 236),
        Elevated = Color.FromRgb(255, 255, 255),
        Input = Color.FromRgb(232, 238, 244),
        Text = Color.FromRgb(16, 22, 30),
        Secondary = Color.FromRgb(74, 86, 102),
        Tertiary = Color.FromRgb(112, 124, 140),
        Disabled = Color.FromRgb(160, 170, 184),
        Hairline = Color.FromArgb(20, 16, 22, 30),
        BorderControl = Color.FromArgb(36, 16, 22, 30),
        Accent = Color.FromRgb(28, 108, 176),
        AccentEnd = Color.FromRgb(56, 148, 214),
        AccentSoft = Color.FromArgb(28, 28, 108, 176),
        AccentOnSolid = Color.FromRgb(255, 255, 255),
        Control = Color.FromRgb(255, 255, 255),
        Track = Color.FromRgb(214, 222, 232),
        SwitchOff = Color.FromRgb(188, 198, 210),
        Done = Color.FromRgb(16, 22, 30),
        DoneText = Color.FromRgb(248, 251, 253),
        Voice = Color.FromRgb(36, 132, 206),
        Danger = Color.FromRgb(188, 52, 48),
        DangerSoft = Color.FromArgb(24, 188, 52, 48),
        Overlay = Color.FromRgb(248, 250, 252),
        OverlayTop = Color.FromRgb(255, 255, 255)
    };

    public static ThemePalette Dark { get; } = new()
    {
        Window = Color.FromRgb(10, 13, 18),
        Sidebar = Color.FromRgb(8, 10, 14),
        Card = Color.FromRgb(16, 20, 28),
        CardTop = Color.FromRgb(20, 26, 36),
        SurfaceHover = Color.FromRgb(24, 31, 42),
        SurfacePress = Color.FromRgb(32, 40, 54),
        Elevated = Color.FromRgb(18, 24, 34),
        Input = Color.FromRgb(8, 11, 16),
        Text = Color.FromRgb(236, 241, 247),
        Secondary = Color.FromRgb(154, 168, 186),
        Tertiary = Color.FromRgb(112, 126, 144),
        Disabled = Color.FromRgb(78, 90, 106),
        Hairline = Color.FromArgb(20, 255, 255, 255),
        BorderControl = Color.FromArgb(32, 255, 255, 255),
        Accent = Color.FromRgb(110, 182, 255),
        AccentEnd = Color.FromRgb(142, 206, 255),
        AccentSoft = Color.FromArgb(36, 110, 182, 255),
        AccentOnSolid = Color.FromRgb(8, 14, 22),
        Control = Color.FromRgb(16, 20, 28),
        Track = Color.FromRgb(36, 46, 60),
        SwitchOff = Color.FromRgb(48, 60, 76),
        Done = Color.FromRgb(236, 241, 247),
        DoneText = Color.FromRgb(10, 13, 18),
        Voice = Color.FromRgb(110, 182, 255),
        Danger = Color.FromRgb(232, 104, 98),
        DangerSoft = Color.FromArgb(34, 232, 104, 98),
        Overlay = Color.FromRgb(8, 10, 14),
        OverlayTop = Color.FromRgb(12, 16, 22)
    };
}

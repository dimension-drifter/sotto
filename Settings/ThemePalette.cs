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
        Window = Color.FromRgb(242, 240, 234),
        Sidebar = Color.FromRgb(234, 232, 226),
        Card = Color.FromRgb(248, 246, 241),
        CardTop = Color.FromRgb(248, 246, 241),
        SurfaceHover = Color.FromRgb(226, 223, 216),
        SurfacePress = Color.FromRgb(216, 213, 206),
        Elevated = Color.FromRgb(248, 246, 241),
        Input = Color.FromRgb(228, 226, 220),
        Text = Color.FromRgb(28, 27, 24),
        Secondary = Color.FromRgb(92, 90, 84),
        Tertiary = Color.FromRgb(122, 119, 112),
        Disabled = Color.FromRgb(160, 156, 148),
        Hairline = Color.FromArgb(28, 28, 27, 24),
        BorderControl = Color.FromArgb(40, 28, 27, 24),
        Accent = Color.FromRgb(224, 79, 51),
        AccentEnd = Color.FromRgb(224, 79, 51),
        AccentSoft = Color.FromArgb(34, 224, 79, 51),
        AccentOnSolid = Color.FromRgb(242, 241, 236),
        Control = Color.FromRgb(226, 223, 216),
        Track = Color.FromRgb(220, 217, 210),
        SwitchOff = Color.FromRgb(196, 192, 184),
        Done = Color.FromRgb(38, 38, 35),
        DoneText = Color.FromRgb(242, 241, 236),
        Voice = Color.FromRgb(224, 79, 51),
        Danger = Color.FromRgb(224, 79, 51),
        DangerSoft = Color.FromArgb(34, 224, 79, 51),
        Overlay = Color.FromRgb(242, 240, 234),
        OverlayTop = Color.FromRgb(248, 246, 241)
    };

    public static ThemePalette Dark { get; } = new()
    {
        Window = Color.FromRgb(17, 17, 16),
        Sidebar = Color.FromRgb(22, 22, 20),
        Card = Color.FromRgb(28, 28, 26),
        CardTop = Color.FromRgb(28, 28, 26),
        SurfaceHover = Color.FromRgb(46, 46, 42),
        SurfacePress = Color.FromRgb(53, 53, 49),
        Elevated = Color.FromRgb(28, 28, 26),
        Input = Color.FromRgb(18, 18, 16),
        Text = Color.FromRgb(242, 241, 236),
        Secondary = Color.FromRgb(157, 155, 147),
        Tertiary = Color.FromRgb(107, 105, 98),
        Disabled = Color.FromRgb(90, 88, 82),
        Hairline = Color.FromArgb(20, 255, 255, 255),
        BorderControl = Color.FromArgb(36, 255, 255, 255),
        Accent = Color.FromRgb(224, 79, 51),
        AccentEnd = Color.FromRgb(224, 79, 51),
        AccentSoft = Color.FromArgb(34, 224, 79, 51),
        AccentOnSolid = Color.FromRgb(242, 241, 236),
        Control = Color.FromRgb(38, 38, 35),
        Track = Color.FromRgb(18, 18, 16),
        SwitchOff = Color.FromRgb(58, 58, 54),
        Done = Color.FromRgb(38, 38, 35),
        DoneText = Color.FromRgb(242, 241, 236),
        Voice = Color.FromRgb(224, 79, 51),
        Danger = Color.FromRgb(224, 79, 51),
        DangerSoft = Color.FromArgb(34, 224, 79, 51),
        Overlay = Color.FromRgb(17, 17, 16),
        OverlayTop = Color.FromRgb(22, 22, 20)
    };
}

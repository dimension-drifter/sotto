using System.Windows.Media;

namespace NotchPrompter.Settings;

internal sealed class ThemePalette
{
    public required Color Window { get; init; }
    public required Color Sidebar { get; init; }
    public required Color Card { get; init; }
    public required Color SurfaceHover { get; init; }
    public required Color Elevated { get; init; }
    public required Color Input { get; init; }
    public required Color Text { get; init; }
    public required Color Secondary { get; init; }
    public required Color Tertiary { get; init; }
    public required Color Disabled { get; init; }
    public required Color Hairline { get; init; }
    public required Color BorderControl { get; init; }
    public required Color Accent { get; init; }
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

    public static ThemePalette Light { get; } = new()
    {
        Window = Color.FromRgb(246, 244, 239),
        Sidebar = Color.FromRgb(246, 244, 239),
        Card = Color.FromRgb(255, 255, 255),
        SurfaceHover = Color.FromRgb(239, 236, 229),
        Elevated = Color.FromRgb(255, 255, 255),
        Input = Color.FromRgb(236, 233, 226),
        Text = Color.FromRgb(24, 23, 21),
        Secondary = Color.FromRgb(87, 83, 76),
        Tertiary = Color.FromRgb(115, 110, 102),
        Disabled = Color.FromRgb(163, 158, 149),
        Hairline = Color.FromArgb(20, 24, 23, 21),
        BorderControl = Color.FromArgb(41, 24, 23, 21),
        Accent = Color.FromRgb(163, 91, 9),
        AccentSoft = Color.FromArgb(28, 163, 91, 9),
        AccentOnSolid = Color.FromRgb(255, 255, 255),
        Control = Color.FromRgb(255, 255, 255),
        Track = Color.FromRgb(220, 216, 207),
        SwitchOff = Color.FromRgb(199, 194, 184),
        Done = Color.FromRgb(24, 23, 21),
        DoneText = Color.FromRgb(250, 249, 246),
        Voice = Color.FromRgb(40, 114, 79),
        Danger = Color.FromRgb(191, 59, 48),
        DangerSoft = Color.FromArgb(26, 191, 59, 48),
        Overlay = Color.FromRgb(250, 249, 246)
    };

    public static ThemePalette Dark { get; } = new()
    {
        Window = Color.FromRgb(20, 19, 18),
        Sidebar = Color.FromRgb(20, 19, 18),
        Card = Color.FromRgb(28, 27, 25),
        SurfaceHover = Color.FromRgb(36, 34, 31),
        Elevated = Color.FromRgb(37, 35, 32),
        Input = Color.FromRgb(15, 14, 13),
        Text = Color.FromRgb(243, 241, 236),
        Secondary = Color.FromRgb(178, 173, 165),
        Tertiary = Color.FromRgb(135, 130, 122),
        Disabled = Color.FromRgb(92, 88, 82),
        Hairline = Color.FromArgb(18, 255, 255, 255),
        BorderControl = Color.FromArgb(31, 255, 255, 255),
        Accent = Color.FromRgb(229, 160, 59),
        AccentSoft = Color.FromArgb(36, 229, 160, 59),
        AccentOnSolid = Color.FromRgb(20, 19, 18),
        Control = Color.FromRgb(28, 27, 25),
        Track = Color.FromRgb(48, 46, 43),
        SwitchOff = Color.FromRgb(61, 58, 54),
        Done = Color.FromRgb(243, 241, 236),
        DoneText = Color.FromRgb(20, 19, 18),
        Voice = Color.FromRgb(85, 181, 133),
        Danger = Color.FromRgb(224, 100, 88),
        DangerSoft = Color.FromArgb(38, 224, 100, 88),
        Overlay = Color.FromRgb(11, 11, 10)
    };
}

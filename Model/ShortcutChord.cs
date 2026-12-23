namespace Sotto.Model;

public sealed class ShortcutChord
{
    public bool Control { get; set; }
    public bool Shift { get; set; }
    public bool Alt { get; set; }
    public bool Win { get; set; }
    public string Key { get; set; } = "";

    public ShortcutChord Clone() => new()
    {
        Control = Control,
        Shift = Shift,
        Alt = Alt,
        Win = Win,
        Key = Key
    };

    public bool SameAs(ShortcutChord other) =>
        Control == other.Control &&
        Shift == other.Shift &&
        Alt == other.Alt &&
        Win == other.Win &&
        string.Equals(Key, other.Key, StringComparison.OrdinalIgnoreCase);

    public string Display()
    {
        var parts = new List<string>();
        if (Control) parts.Add("Ctrl");
        if (Shift) parts.Add("Shift");
        if (Alt) parts.Add("Alt");
        if (Win) parts.Add("Win");
        parts.Add(PrettyKey(Key));
        return string.Join(" + ", parts);
    }

    public static ShortcutChord CtrlShift(string key) => new()
    {
        Control = true,
        Shift = true,
        Key = key
    };

    public static string PrettyKey(string key) => key switch
    {
        "Left" => "Left",
        "Right" => "Right",
        "Up" => "Up",
        "Down" => "Down",
        "Space" => "Space",
        "PageUp" => "PageUp",
        "PageDown" => "PageDown",
        _ => key.Length == 1 ? key.ToUpperInvariant() : key
    };
}

public sealed class ShortcutMap
{
    public ShortcutChord Play { get; set; } = ShortcutChord.CtrlShift("P");
    public ShortcutChord Hide { get; set; } = ShortcutChord.CtrlShift("H");
    public ShortcutChord Slower { get; set; } = ShortcutChord.CtrlShift("Left");
    public ShortcutChord Faster { get; set; } = ShortcutChord.CtrlShift("Right");
    public ShortcutChord Up { get; set; } = ShortcutChord.CtrlShift("Up");
    public ShortcutChord Down { get; set; } = ShortcutChord.CtrlShift("Down");
    public ShortcutChord NextSection { get; set; } = ShortcutChord.CtrlShift("PageDown");
    public ShortcutChord PreviousSection { get; set; } = ShortcutChord.CtrlShift("PageUp");
    public ShortcutChord QuickScript { get; set; } = ShortcutChord.CtrlShift("V");

    public ShortcutMap Clone() => new()
    {
        Play = Play.Clone(),
        Hide = Hide.Clone(),
        Slower = Slower.Clone(),
        Faster = Faster.Clone(),
        Up = Up.Clone(),
        Down = Down.Clone(),
        NextSection = NextSection.Clone(),
        PreviousSection = PreviousSection.Clone(),
        QuickScript = QuickScript.Clone()
    };

    public ShortcutChord this[string action]
    {
        get => action switch
        {
            "play" => Play,
            "hide" => Hide,
            "slower" => Slower,
            "faster" => Faster,
            "up" => Up,
            "down" => Down,
            "next" => NextSection,
            "previous" => PreviousSection,
            "quick" => QuickScript,
            _ => Play
        };
        set
        {
            switch (action)
            {
                case "play": Play = value; break;
                case "hide": Hide = value; break;
                case "slower": Slower = value; break;
                case "faster": Faster = value; break;
                case "up": Up = value; break;
                case "down": Down = value; break;
                case "next": NextSection = value; break;
                case "previous": PreviousSection = value; break;
                case "quick": QuickScript = value; break;
            }
        }
    }

    public IEnumerable<(string Action, ShortcutChord Chord)> All()
    {
        yield return ("play", Play);
        yield return ("hide", Hide);
        yield return ("slower", Slower);
        yield return ("faster", Faster);
        yield return ("up", Up);
        yield return ("down", Down);
        yield return ("next", NextSection);
        yield return ("previous", PreviousSection);
        yield return ("quick", QuickScript);
    }
}

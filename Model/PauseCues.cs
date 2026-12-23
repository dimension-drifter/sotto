using System.Text.RegularExpressions;

namespace Sotto.Model;

public sealed class PauseCue
{
    public required int StartIndex { get; init; }
    public required double Seconds { get; init; }
}

public static class PauseCues
{
    private static readonly Regex Pause = new(@"\[pause(?:\s+(\d+(?:\.\d+)?)\s*s)?\]", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static List<PauseCue> Parse(string script)
    {
        var cues = new List<PauseCue>();
        if (string.IsNullOrEmpty(script))
            return cues;

        foreach (Match match in Pause.Matches(script.Replace("\r\n", "\n")))
        {
            double seconds = 2.0;
            if (match.Groups[1].Success && double.TryParse(match.Groups[1].Value, out double parsed) && parsed > 0)
                seconds = parsed;
            cues.Add(new PauseCue { StartIndex = match.Index, Seconds = seconds });
        }

        return cues;
    }

    public static double TotalSeconds(string script) => Parse(script).Sum(cue => cue.Seconds);
}

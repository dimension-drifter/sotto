using System.IO;
using System.Text.RegularExpressions;

namespace Sotto.Model;

public sealed class ScriptSection
{
    public required string Title { get; init; }
    public required int StartIndex { get; init; }
    public required string Preview { get; init; }
}

public static class ScriptSections
{
    private static readonly Regex Heading = new(@"^#{1,3}\s+(.+)$", RegexOptions.Compiled);

    public static List<ScriptSection> Parse(string script)
    {
        var sections = new List<ScriptSection>();
        if (string.IsNullOrEmpty(script))
            return sections;

        int index = 0;
        int number = 1;
        string normalized = script.Replace("\r\n", "\n");
        using var reader = new StringReader(normalized);
        string? line;
        while ((line = reader.ReadLine()) != null)
        {
            string trimmed = line.Trim();
            if (trimmed == "---")
            {
                sections.Add(new ScriptSection
                {
                    Title = "Section " + number,
                    StartIndex = index,
                    Preview = PreviewAfter(normalized, index + line.Length + 1)
                });
                number++;
            }
            else
            {
                var match = Heading.Match(trimmed);
                if (match.Success)
                {
                    sections.Add(new ScriptSection
                    {
                        Title = match.Groups[1].Value.Trim(),
                        StartIndex = index,
                        Preview = PreviewAfter(normalized, index + line.Length + 1)
                    });
                    number++;
                }
            }

            index += line.Length + 1;
        }

        return sections;
    }

    public static int CurrentIndex(IReadOnlyList<ScriptSection> sections, Func<int, double> offsetForIndex, double offset)
    {
        int current = 0;
        for (int i = 0; i < sections.Count; i++)
        {
            if (offsetForIndex(sections[i].StartIndex) <= offset + 0.5)
                current = i;
        }
        return current;
    }

    private static string PreviewAfter(string script, int start)
    {
        if (start >= script.Length)
            return "";
        using var reader = new StringReader(script[start..]);
        string? line;
        while ((line = reader.ReadLine()) != null)
        {
            string trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed == "---" || Heading.IsMatch(trimmed))
                continue;
            trimmed = Regex.Replace(trimmed, @"\[[^\]]+\]", " ").Trim();
            if (trimmed.Length == 0)
                continue;
            return trimmed.Length <= 72 ? trimmed : trimmed[..69] + "…";
        }
        return "";
    }

    public static int WordCount(string script)
    {
        if (string.IsNullOrWhiteSpace(script))
            return 0;
        var cleaned = Regex.Replace(script, @"\[[^\]]+\]", " ");
        cleaned = Regex.Replace(cleaned, @"^#{1,3}\s+", "", RegexOptions.Multiline);
        cleaned = cleaned.Replace("---", " ");
        return cleaned.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
    }

    public static int ReadTimeSeconds(int words) =>
        words <= 0 ? 0 : Math.Max(1, (int)Math.Round(words / 140.0 * 60.0));

    public static string ReadTimeLabel(int words)
    {
        int seconds = ReadTimeSeconds(words);
        return $"{seconds / 60}:{seconds % 60:00}";
    }

    public static string FormatClock(double seconds)
    {
        int whole = Math.Max(0, (int)Math.Round(seconds));
        return $"{whole / 60}:{whole % 60:00}";
    }
}

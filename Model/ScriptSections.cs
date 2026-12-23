using System.IO;
using System.Text.RegularExpressions;

namespace NotchPrompter.Model;

public sealed class ScriptSection
{
    public required string Title { get; init; }
    public required int StartIndex { get; init; }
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
        using var reader = new StringReader(script.Replace("\r\n", "\n"));
        string? line;
        while ((line = reader.ReadLine()) != null)
        {
            string trimmed = line.Trim();
            if (trimmed == "---")
            {
                sections.Add(new ScriptSection
                {
                    Title = "Section " + number,
                    StartIndex = index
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
                        StartIndex = index
                    });
                    number++;
                }
            }

            index += line.Length + 1;
        }

        return sections;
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

    public static string ReadTimeLabel(int words)
    {
        int seconds = words <= 0 ? 0 : Math.Max(1, (int)Math.Round(words / 140.0 * 60.0));
        return $"{seconds / 60}:{seconds % 60:00}";
    }
}

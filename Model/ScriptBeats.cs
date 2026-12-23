using System.IO;
using System.Text.RegularExpressions;

namespace Sotto.Model;

public sealed class ScriptBeat
{
    public required string Title { get; init; }
    public required string Body { get; init; }
    public required int StartIndex { get; init; }
}

public static class ScriptBeats
{
    private static readonly Regex Heading = new(@"^#{1,3}\s+(.+)$", RegexOptions.Compiled);

    public static List<ScriptBeat> Parse(string script)
    {
        string normalized = AppSettings.NormalizeNewlines(script);
        var headings = SplitHeadings(normalized);
        if (headings.Count > 0)
            return headings;
        return SplitParagraphs(normalized);
    }

    public static int CurrentIndex(IReadOnlyList<ScriptBeat> beats, int beatIndex) =>
        beats.Count == 0 ? 0 : Math.Clamp(beatIndex, 0, beats.Count - 1);

    private static List<ScriptBeat> SplitHeadings(string script)
    {
        var beats = new List<ScriptBeat>();
        if (string.IsNullOrWhiteSpace(script))
            return beats;

        var lines = ReadLines(script);
        bool anyHeading = lines.Any(line => Heading.IsMatch(line.Text.Trim()) || line.Text.Trim() == "---");
        if (!anyHeading)
            return beats;

        string title = "Start";
        int start = 0;
        var body = new List<string>();
        foreach (var line in lines)
        {
            string trimmed = line.Text.Trim();
            var heading = Heading.Match(trimmed);
            bool split = heading.Success || trimmed == "---";
            if (!split)
            {
                body.Add(line.Text);
                continue;
            }

            AddBeat(beats, title, body, start);
            title = heading.Success ? heading.Groups[1].Value.Trim() : "Section " + (beats.Count + 1);
            start = line.Index;
            body.Clear();
        }

        AddBeat(beats, title, body, start);
        return beats;
    }

    private static List<ScriptBeat> SplitParagraphs(string script)
    {
        var beats = new List<ScriptBeat>();
        if (string.IsNullOrWhiteSpace(script))
            return beats;

        var lines = ReadLines(script);
        var body = new List<string>();
        int start = 0;
        foreach (var line in lines)
        {
            if (line.Text.Trim().Length == 0)
            {
                AddParagraph(beats, body, start);
                body.Clear();
                start = line.Index + line.Text.Length + 1;
                continue;
            }

            if (body.Count == 0)
                start = line.Index;
            body.Add(line.Text);
        }

        AddParagraph(beats, body, start);
        return beats;
    }

    private static void AddBeat(List<ScriptBeat> beats, string title, List<string> body, int start)
    {
        string text = string.Join("\n", body).Trim();
        if (beats.Count == 0 && text.Length == 0 && title == "Start")
            return;
        beats.Add(new ScriptBeat
        {
            Title = string.IsNullOrWhiteSpace(title) ? "Beat " + (beats.Count + 1) : title,
            Body = text,
            StartIndex = start
        });
    }

    private static void AddParagraph(List<ScriptBeat> beats, List<string> body, int start)
    {
        string text = string.Join("\n", body).Trim();
        if (text.Length == 0)
            return;
        string title = text.Split('\n')[0].Trim();
        if (title.Length > 42)
            title = title[..39] + "...";
        beats.Add(new ScriptBeat
        {
            Title = title,
            Body = text,
            StartIndex = start
        });
    }

    private static List<(int Index, string Text)> ReadLines(string script)
    {
        var lines = new List<(int, string)>();
        int index = 0;
        using var reader = new StringReader(script);
        string? line;
        while ((line = reader.ReadLine()) != null)
        {
            lines.Add((index, line));
            index += line.Length + 1;
        }
        return lines;
    }
}

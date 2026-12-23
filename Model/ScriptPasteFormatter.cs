using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Sotto.Model;

public static class ScriptPasteFormatter
{
    private static readonly Regex AtxHeading = new(@"^(#{1,6})\s+(.+?)\s*#*\s*$", RegexOptions.Compiled);
    private static readonly Regex SetextH1 = new(@"^={3,}\s*$", RegexOptions.Compiled);
    private static readonly Regex SetextH2 = new(@"^-{3,}\s*$", RegexOptions.Compiled);
    private static readonly Regex FenceLine = new(@"^\s*(`{3,}|~{3,})", RegexOptions.Compiled);
    private static readonly Regex HorizontalRule = new(@"^\s*(\*\s*\*\s*\*[\*\s]*|_\s*_\s*_[_\s]*|-\s*-\s*-[-\s]*)$", RegexOptions.Compiled);
    private static readonly Regex BlockquotePrefix = new(@"^\s*>\s?", RegexOptions.Compiled);
    private static readonly Regex TaskListPrefix = new(@"^\s*[-*+]\s+\[[ xX]\]\s+", RegexOptions.Compiled);
    private static readonly Regex BulletListPrefix = new(@"^\s*[-*+]\s+", RegexOptions.Compiled);
    private static readonly Regex OrderedListPrefix = new(@"^\s*\d+[.)]\s+", RegexOptions.Compiled);
    private static readonly Regex TableSeparator = new(@"^\s*\|?\s*:?-{3,}:?\s*(\|\s*:?-{3,}:?\s*)+\|?\s*$", RegexOptions.Compiled);
    private static readonly Regex ImagePattern = new(@"!\[([^\]]*)\]\([^)]+\)", RegexOptions.Compiled);
    private static readonly Regex LinkPattern = new(@"\[([^\]]+)\]\(([^)]+)\)", RegexOptions.Compiled);
    private static readonly Regex BoldStarPattern = new(@"\*\*(.+?)\*\*", RegexOptions.Compiled);
    private static readonly Regex BoldUnderPattern = new(@"__(.+?)__", RegexOptions.Compiled);
    private static readonly Regex StrikePattern = new(@"~~(.+?)~~", RegexOptions.Compiled);
    private static readonly Regex InlineCodePattern = new(@"`([^`]+)`", RegexOptions.Compiled);
    private static readonly Regex ItalicStarPattern = new(@"(?<!\*)\*(?!\s)(.+?)(?<!\s)\*(?!\*)", RegexOptions.Compiled);
    private static readonly Regex ItalicUnderPattern = new(@"(?<![A-Za-z0-9_])_(?!\s)(.+?)(?<!\s)_(?![A-Za-z0-9_])", RegexOptions.Compiled);
    private static readonly Regex MultipleBlankLines = new(@"\n{3,}", RegexOptions.Compiled);

    private static readonly HashSet<string> HeadingKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "title", "heading", "header", "section", "chapter", "scene", "slide", "topic", "name", "label"
    };

    private static readonly HashSet<string> CueKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "cue", "cues", "direction", "stage_direction", "stagedirection", "note", "notes"
    };

    private static readonly HashSet<string> MetadataKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "id", "uuid", "guid", "slug", "type", "kind", "status", "state", "version", "schema", "$schema",
        "created", "createdat", "created_at", "updated", "updatedat", "updated_at", "timestamp", "date",
        "url", "uri", "href", "link", "image", "icon", "color", "theme", "lang", "language", "locale",
        "index", "order", "position", "duration", "seconds", "width", "height", "speed", "fontsize"
    };

    public static string Format(string? raw)
    {
        if (string.IsNullOrEmpty(raw))
            return "";

        string normalized = AppSettings.NormalizeNewlines(raw);

        if (TryFormatJson(normalized, out string jsonResult))
            return jsonResult;

        if (LooksLikeMarkdown(normalized))
            return FormatMarkdown(normalized);

        return normalized;
    }

    public static bool TryFormatJson(string text, out string formatted)
    {
        formatted = "";
        string trimmed = text.Trim();
        if (trimmed.Length < 2)
            return false;

        char first = trimmed[0];
        char last = trimmed[^1];
        if (!((first == '{' && last == '}') || (first == '[' && last == ']')))
            return false;

        try
        {
            using var doc = JsonDocument.Parse(trimmed, new JsonDocumentOptions
            {
                AllowTrailingCommas = true,
                CommentHandling = JsonCommentHandling.Skip
            });

            var blocks = new List<string>();
            ExtractJsonElement(doc.RootElement, blocks);

            string joined = string.Join("\n\n", blocks.Where(b => !string.IsNullOrWhiteSpace(b)));
            joined = MultipleBlankLines.Replace(joined, "\n\n").Trim();
            if (joined.Length == 0)
                return false;

            formatted = joined;
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static void ExtractJsonElement(JsonElement element, List<string> blocks)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.String:
            {
                string? value = element.GetString();
                if (!string.IsNullOrWhiteSpace(value))
                    blocks.Add(CleanJsonString(value));
                break;
            }
            case JsonValueKind.Array:
            {
                var plainStrings = new List<string>();
                foreach (var item in element.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String)
                    {
                        string? s = item.GetString();
                        if (!string.IsNullOrWhiteSpace(s))
                            plainStrings.Add(CleanJsonString(s));
                    }
                    else
                    {
                        if (plainStrings.Count > 0)
                        {
                            blocks.Add(string.Join("\n", plainStrings));
                            plainStrings.Clear();
                        }
                        ExtractJsonElement(item, blocks);
                    }
                }
                if (plainStrings.Count > 0)
                    blocks.Add(string.Join("\n", plainStrings));
                break;
            }
            case JsonValueKind.Object:
            {
                ExtractJsonObject(element, blocks);
                break;
            }
        }
    }

    private static void ExtractJsonObject(JsonElement obj, List<string> blocks)
    {
        var props = new List<JsonProperty>();
        foreach (var prop in obj.EnumerateObject())
            props.Add(prop);

        if (props.Count == 0)
            return;

        bool hasContentFields = props.Any(p => !MetadataKeys.Contains(p.Name) && HasReadableText(p.Value));
        var localLines = new List<string>();

        // Emit heading-like string fields first so they become Sotto section lines.
        foreach (var prop in props)
        {
            if (HeadingKeys.Contains(prop.Name) && prop.Value.ValueKind == JsonValueKind.String)
            {
                string? heading = prop.Value.GetString();
                if (!string.IsNullOrWhiteSpace(heading))
                    localLines.Add("# " + CleanInlineMarkdown(heading.Trim()));
            }
        }

        // Emit cue fields and body text fields in property order.
        foreach (var prop in props)
        {
            if (HeadingKeys.Contains(prop.Name) && prop.Value.ValueKind == JsonValueKind.String)
                continue;
            if (hasContentFields && MetadataKeys.Contains(prop.Name))
                continue;

            if (prop.Value.ValueKind == JsonValueKind.String)
            {
                string? value = prop.Value.GetString();
                if (string.IsNullOrWhiteSpace(value))
                    continue;

                string cleaned = CleanJsonString(value);
                if (CueKeys.Contains(prop.Name) && !cleaned.StartsWith("["))
                    localLines.Add($"[{cleaned}]");
                else
                    localLines.Add(cleaned);
            }
            else if (prop.Value.ValueKind is JsonValueKind.Array or JsonValueKind.Object)
            {
                if (localLines.Count > 0)
                {
                    blocks.Add(string.Join("\n", localLines));
                    localLines.Clear();
                }
                ExtractJsonElement(prop.Value, blocks);
            }
        }

        if (localLines.Count > 0)
            blocks.Add(string.Join("\n", localLines));
    }

    private static bool HasReadableText(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.String => !string.IsNullOrWhiteSpace(element.GetString()),
            JsonValueKind.Array => element.EnumerateArray().Any(HasReadableText),
            JsonValueKind.Object => element.EnumerateObject().Any(p => !MetadataKeys.Contains(p.Name) && HasReadableText(p.Value)),
            _ => false
        };
    }

    private static string CleanJsonString(string value)
    {
        string normalized = AppSettings.NormalizeNewlines(value).Trim();
        return LooksLikeMarkdown(normalized) ? FormatMarkdown(normalized) : normalized;
    }

    public static bool LooksLikeMarkdown(string text)
    {
        string[] lines = text.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            if (FenceLine.IsMatch(line))
                return true;
            if (AtxHeading.IsMatch(line))
            {
                // Headings deeper than ### or containing inline markdown need transformation.
                var m = AtxHeading.Match(line);
                if (m.Groups[1].Value.Length > 3 || HasInlineMarkdown(m.Groups[2].Value))
                    return true;
                // A standard # Heading alongside other markdown cues also qualifies; keep checking.
            }
            if (i > 0 && !string.IsNullOrWhiteSpace(lines[i - 1]) && (SetextH1.IsMatch(line) || SetextH2.IsMatch(line)))
                return true;
            if (BlockquotePrefix.IsMatch(line))
                return true;
            if (TaskListPrefix.IsMatch(line) || BulletListPrefix.IsMatch(line) || OrderedListPrefix.IsMatch(line))
                return true;
            if (TableSeparator.IsMatch(line))
                return true;
            if (HorizontalRule.IsMatch(line) && line.Trim() != "---")
                return true;
            if (HasInlineMarkdown(line))
                return true;
        }
        return false;
    }

    private static bool HasInlineMarkdown(string line) =>
        ImagePattern.IsMatch(line) ||
        LinkPattern.IsMatch(line) ||
        BoldStarPattern.IsMatch(line) ||
        BoldUnderPattern.IsMatch(line) ||
        StrikePattern.IsMatch(line) ||
        InlineCodePattern.IsMatch(line) ||
        ItalicStarPattern.IsMatch(line) ||
        ItalicUnderPattern.IsMatch(line);

    public static string FormatMarkdown(string text)
    {
        string[] lines = text.Split('\n');
        var output = new List<string>(lines.Length);
        bool inFence = false;

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];

            if (FenceLine.IsMatch(line))
            {
                inFence = !inFence;
                continue;
            }

            if (inFence)
            {
                output.Add(line.TrimEnd());
                continue;
            }

            if (i + 1 < lines.Length && !string.IsNullOrWhiteSpace(line))
            {
                if (SetextH1.IsMatch(lines[i + 1]))
                {
                    output.Add("# " + CleanInlineMarkdown(line.Trim()));
                    i++;
                    continue;
                }
                if (SetextH2.IsMatch(lines[i + 1]))
                {
                    output.Add("## " + CleanInlineMarkdown(line.Trim()));
                    i++;
                    continue;
                }
            }

            var heading = AtxHeading.Match(line);
            if (heading.Success)
            {
                int level = Math.Min(3, heading.Groups[1].Value.Length);
                string hashes = new('#', level);
                output.Add($"{hashes} {CleanInlineMarkdown(heading.Groups[2].Value.Trim())}");
                continue;
            }

            if (TableSeparator.IsMatch(line))
                continue;

            if (line.TrimStart().StartsWith('|') && line.TrimEnd().EndsWith('|') && line.Count(c => c == '|') >= 2)
            {
                var cells = line.Trim().Trim('|').Split('|')
                    .Select(c => CleanInlineMarkdown(c.Trim()))
                    .Where(c => c.Length > 0)
                    .ToArray();
                if (cells.Length > 0)
                    output.Add(string.Join(" — ", cells));
                continue;
            }

            if (HorizontalRule.IsMatch(line))
            {
                output.Add("---");
                continue;
            }

            string work = line;
            while (BlockquotePrefix.IsMatch(work))
                work = BlockquotePrefix.Replace(work, "", 1);

            if (TaskListPrefix.IsMatch(work))
                work = TaskListPrefix.Replace(work, "", 1);
            else if (BulletListPrefix.IsMatch(work))
                work = BulletListPrefix.Replace(work, "", 1);
            else if (OrderedListPrefix.IsMatch(work))
                work = OrderedListPrefix.Replace(work, "", 1);

            output.Add(CleanInlineMarkdown(work).TrimEnd());
        }

        string joined = string.Join("\n", output);
        joined = MultipleBlankLines.Replace(joined, "\n\n");
        return joined.Trim('\n');
    }

    private static string CleanInlineMarkdown(string text)
    {
        if (string.IsNullOrEmpty(text))
            return "";

        string s = ImagePattern.Replace(text, "$1");
        s = LinkPattern.Replace(s, "$1");
        s = InlineCodePattern.Replace(s, "$1");
        s = BoldStarPattern.Replace(s, "$1");
        s = BoldUnderPattern.Replace(s, "$1");
        s = StrikePattern.Replace(s, "$1");
        s = ItalicStarPattern.Replace(s, "$1");
        s = ItalicUnderPattern.Replace(s, "$1");
        return s;
    }
}

using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Documents;
using System.Xml.Linq;
using Sotto.Model;

namespace Sotto.Services;

internal static class ScriptFiles
{
    public static readonly string ImportFilter =
        "Scripts|*.txt;*.md;*.markdown;*.docx;*.rtf;*.html;*.htm;*.pdf|Text|*.txt|Markdown|*.md;*.markdown|Word|*.docx|Rich Text|*.rtf|HTML|*.html;*.htm|PDF|*.pdf";

    public static bool IsSupported(string path)
    {
        string ext = Path.GetExtension(path).ToLowerInvariant();
        return ext is ".txt" or ".text" or ".md" or ".markdown" or ".docx" or ".rtf" or ".html" or ".htm" or ".pdf";
    }

    public static string Read(string path)
    {
        string ext = Path.GetExtension(path).ToLowerInvariant();
        string text = ext switch
        {
            ".docx" => ReadDocx(path),
            ".rtf" => ReadRtf(path),
            ".html" or ".htm" => ReadHtml(path),
            ".pdf" => ReadPdf(path),
            _ => File.ReadAllText(path)
        };
        return AppSettings.NormalizeNewlines(text);
    }

    public static void WriteText(string path, string body)
    {
        File.WriteAllText(path, body ?? "", new UTF8Encoding(false));
    }

    public static string NameFromPath(string path)
    {
        string name = Path.GetFileNameWithoutExtension(path);
        return string.IsNullOrWhiteSpace(name) ? "Imported" : name;
    }

    private static string ReadDocx(string path)
    {
        using var zip = ZipFile.OpenRead(path);
        var entry = zip.Entries.FirstOrDefault(e =>
            e.FullName.Replace('\\', '/').Equals("word/document.xml", StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidDataException("This Word file has no document body.");
        using var stream = entry.Open();
        var xml = XDocument.Load(stream);
        XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
        var lines = new List<string>();
        foreach (var paragraph in xml.Descendants(w + "p"))
        {
            var text = string.Concat(paragraph.Descendants(w + "t").Select(t => t.Value));
            lines.Add(text);
        }
        return string.Join("\n", lines).TrimEnd();
    }

    private static string ReadRtf(string path)
    {
        var document = new FlowDocument();
        var range = new TextRange(document.ContentStart, document.ContentEnd);
        using var stream = File.OpenRead(path);
        range.Load(stream, DataFormats.Rtf);
        return range.Text.TrimEnd();
    }

    private static string ReadHtml(string path)
    {
        string html = File.ReadAllText(path);
        html = Regex.Replace(html, @"<(script|style)[\s\S]*?</\1>", " ", RegexOptions.IgnoreCase);
        html = Regex.Replace(html, @"<(br|/?p|/?div|/?h[1-6]|/?li|/?tr)[^>]*>", "\n", RegexOptions.IgnoreCase);
        html = Regex.Replace(html, @"<[^>]+>", " ");
        html = System.Net.WebUtility.HtmlDecode(html);
        html = Regex.Replace(html, @"[ \t]+\n", "\n");
        html = Regex.Replace(html, @"\n{3,}", "\n\n");
        return html.Trim();
    }

    private static string ReadPdf(string path)
    {
        byte[] bytes = File.ReadAllBytes(path);
        string raw = Encoding.Latin1.GetString(bytes);
        var chunks = new List<string>();
        int cursor = 0;
        while (true)
        {
            int streamAt = raw.IndexOf("stream", cursor, StringComparison.Ordinal);
            if (streamAt < 0)
                break;
            int dataStart = streamAt + 6;
            if (dataStart < raw.Length && raw[dataStart] == '\r')
                dataStart++;
            if (dataStart < raw.Length && raw[dataStart] == '\n')
                dataStart++;
            int endAt = raw.IndexOf("endstream", dataStart, StringComparison.Ordinal);
            if (endAt < 0)
                break;

            string header = raw[Math.Max(0, streamAt - 180)..streamAt];
            byte[] payload = bytes[dataStart..endAt];
            if (header.Contains("/FlateDecode", StringComparison.Ordinal))
            {
                try
                {
                    payload = Inflate(payload);
                }
                catch
                {
                    cursor = endAt + 9;
                    continue;
                }
            }

            string content = Encoding.Latin1.GetString(payload);
            chunks.AddRange(ExtractPdfText(content));
            cursor = endAt + 9;
        }

        string text = string.Join("\n", chunks.Where(s => s.Length > 0)).Trim();
        if (text.Length == 0)
            throw new InvalidDataException("This PDF has no extractable text.");
        return text;
    }

    private static byte[] Inflate(byte[] payload)
    {
        int skip = payload.Length > 2 && payload[0] == 0x78 ? 2 : 0;
        using var input = new MemoryStream(payload, skip, payload.Length - skip);
        using var deflate = new DeflateStream(input, CompressionMode.Decompress);
        using var output = new MemoryStream();
        deflate.CopyTo(output);
        return output.ToArray();
    }

    private static IEnumerable<string> ExtractPdfText(string content)
    {
        foreach (Match match in Regex.Matches(content, @"\((?:\\.|[^\\)])*\)\s*Tj"))
        {
            string inner = match.Value;
            int open = inner.IndexOf('(');
            int close = inner.LastIndexOf(')');
            if (open >= 0 && close > open)
                yield return UnescapePdf(inner[(open + 1)..close]);
        }

        foreach (Match match in Regex.Matches(content, @"\[(.*?)\]\s*TJ", RegexOptions.Singleline))
        {
            var parts = new StringBuilder();
            foreach (Match piece in Regex.Matches(match.Groups[1].Value, @"\((?:\\.|[^\\)])*\)"))
            {
                string token = piece.Value;
                parts.Append(UnescapePdf(token[1..^1]));
            }
            if (parts.Length > 0)
                yield return parts.ToString();
        }
    }

    private static string UnescapePdf(string value)
    {
        return value
            .Replace("\\n", "\n")
            .Replace("\\r", "\r")
            .Replace("\\t", "\t")
            .Replace("\\(", "(")
            .Replace("\\)", ")")
            .Replace("\\\\", "\\");
    }
}

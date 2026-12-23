using System.IO;
using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using NotchPrompter.Model;

namespace NotchPrompter.Services;

internal static class ScriptFiles
{
    public static string Read(string path)
    {
        string ext = Path.GetExtension(path).ToLowerInvariant();
        string text = ext switch
        {
            ".docx" => ReadDocx(path),
            ".md" or ".markdown" or ".txt" or ".text" => File.ReadAllText(path),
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
}

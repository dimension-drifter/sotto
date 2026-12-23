using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Sotto.Model;

namespace Sotto.Overlay;

internal static class ScriptLayout
{
    public static readonly Regex CuePattern = new(@"\[[^\]]+\]", RegexOptions.Compiled);
    private static readonly Regex HeadingLine = new(@"^(#{1,3})\s+(.+)$", RegexOptions.Compiled);

    public static FontFamily ResolveFont(string design) => design switch
    {
        "serif" => new FontFamily(new Uri("pack://application:,,,/"), "./Assets/Fonts/#EB Garamond"),

        "rounded" => new FontFamily(new Uri("pack://application:,,,/"), "./Fonts/#Nunito"),
        "monospaced" => new FontFamily(new Uri("pack://application:,,,/"), "./Assets/Fonts/#JetBrains Mono"),
        _ => new FontFamily(new Uri("pack://application:,,,/"), "./Assets/Fonts/#Figtree")
    };

    public static TextAlignment ResolveAlign(string align) => align switch
    {
        "leading" => TextAlignment.Left,
        "trailing" => TextAlignment.Right,
        _ => TextAlignment.Center
    };

    public static Color ResolveTextColor(AppSettings settings)
    {
        return settings.TextColor switch
        {
            "white" => Colors.White,
            "black" => Color.FromRgb(20, 22, 26),
            "green" => Color.FromRgb(107, 217, 138),
            "cyan" => Color.FromRgb(103, 208, 229),
            "yellow" => Color.FromRgb(242, 206, 91),
            "magenta" => Color.FromRgb(232, 130, 200),
            _ => Color.FromRgb(246, 245, 240)
        };
    }

    public static double OffsetForIndex(AppSettings settings, int startIndex)
    {
        if (startIndex <= 0)
            return 0;

        string script = settings.Script.Replace("\r\n", "\n");
        if (startIndex > script.Length)
            startIndex = script.Length;

        string prefix = script[..startIndex].TrimEnd('\n');
        if (prefix.Length == 0)
            return 0;

        var block = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var clone = settings.Clone();
        clone.Script = prefix;
        Fill(block, clone, Brushes.White);
        block.Width = Math.Max(40, settings.Width);
        block.Measure(new Size(block.Width, double.PositiveInfinity));
        return Math.Max(0, block.DesiredSize.Height - settings.FontSize);
    }

    public static void Fill(TextBlock block, AppSettings settings, Brush textBrush, bool includeEnd = true)
    {
        block.Inlines.Clear();
        block.FontFamily = ResolveFont(settings.FontDesign);
        block.FontSize = settings.FontSize;
        block.FontWeight = FontWeights.Regular;
        block.TextAlignment = ResolveAlign(settings.TextAlignment);
        block.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        block.LineHeight = Math.Max(settings.FontSize * 1.20, settings.FontSize + settings.LineSpacing);
        block.Foreground = textBrush;

        var body = settings.Script;
        var placeholder = string.IsNullOrWhiteSpace(body);
        if (placeholder)
            body = "Add a script in Settings...";

        AppendStyled(block, body, textBrush, placeholder);

        if (!includeEnd)
            return;

        block.Inlines.Add(new LineBreak());
        block.Inlines.Add(new LineBreak());
        AppendStyled(block, "[end]", textBrush, false);
    }

    private static void AppendStyled(TextBlock block, string text, Brush textBrush, bool placeholder)
    {
        var fade = textBrush.Clone();
        fade.Opacity = placeholder ? 0.52 : 1;
        var cueBrush = textBrush.Clone();
        cueBrush.Opacity = 0.42;
        var dividerBrush = textBrush.Clone();
        dividerBrush.Opacity = 0.28;

        string[] lines = text.Replace("\r\n", "\n").Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            if (i > 0)
                block.Inlines.Add(new LineBreak());

            string line = lines[i];
            if (line.Length == 0)
                continue;

            string trimmed = line.Trim();
            if (!placeholder && trimmed == "---")
            {
                block.Inlines.Add(new Run("———") { Foreground = dividerBrush });
                continue;
            }

            var heading = !placeholder ? HeadingLine.Match(trimmed) : Match.Empty;
            if (heading.Success)
            {
                block.Inlines.Add(new Run("· ") { Foreground = dividerBrush, FontWeight = FontWeights.SemiBold });
                AppendLineRuns(block, heading.Groups[2].Value.Trim(), fade, cueBrush, true);
                continue;
            }

            AppendLineRuns(block, line, fade, cueBrush, false);
        }
    }

    private static void AppendLineRuns(TextBlock block, string line, Brush textBrush, Brush cueBrush, bool isHeading)
    {
        int index = 0;
        foreach (Match match in CuePattern.Matches(line))
        {
            if (match.Index > index)
            {
                block.Inlines.Add(new Run(line[index..match.Index])
                {
                    Foreground = textBrush,
                    FontWeight = isHeading ? FontWeights.SemiBold : FontWeights.Regular
                });
            }

            block.Inlines.Add(new Run(match.Value)
            {
                FontStyle = FontStyles.Normal,
                Foreground = cueBrush,
                Background = new SolidColorBrush(Color.FromArgb(40, 246, 245, 240))
            });
            index = match.Index + match.Length;
        }

        if (index < line.Length)
        {
            block.Inlines.Add(new Run(line[index..])
            {
                Foreground = textBrush,
                FontWeight = isHeading ? FontWeights.SemiBold : FontWeights.Regular
            });
        }
    }
}

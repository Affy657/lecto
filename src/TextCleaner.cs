using System.Text;
using System.Text.RegularExpressions;

namespace LisMoi;

static partial class TextCleaner
{
    public static string ForSpeech(string text)
    {
        var result = new StringBuilder();
        foreach (var raw in text.Replace("\r\n", "\n").Split('\n'))
        {
            var line = Url().Replace(raw, "");
            line = LineMarker().Replace(line, "");
            line = line.Replace("**", "").Replace("__", "").Replace("`", "").Replace("*", "");
            line = line.Replace("|", ", ");
            line = Spaces().Replace(line, " ").Trim(' ', ',');

            if (!line.Any(char.IsLetterOrDigit))
                continue;

            if (!".!?:;…,".Contains(line[^1]))
                line += ".";

            result.Append(line).Append(' ');
        }

        return result.ToString().Trim();
    }

    [GeneratedRegex(@"https?://\S+")]
    private static partial Regex Url();

    [GeneratedRegex(@"^\s*(#{1,6}\s+|>\s*|[-+•]\s+|\*\s+)")]
    private static partial Regex LineMarker();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}

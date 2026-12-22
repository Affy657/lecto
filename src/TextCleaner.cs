using System.Text;
using System.Text.RegularExpressions;

namespace Lecto;

static partial class TextCleaner
{
    /// <param name="html">La version HTML du même texte, si l'appli l'a copiée : elle dit où est le code.</param>
    public static string ForSpeech(string text, string? html = null)
    {
        var result = new StringBuilder();
        foreach (var raw in CodeBlocks.Announce(text, html).Split('\n'))
        {
            var line = Url().Replace(raw, "");
            line = FilePaths.Shorten(line);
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

using System.Net;
using System.Text.RegularExpressions;

namespace Lecto;

/// <summary>Remplace les blocs de code par une annonce courte, au lieu de les lire caractère par caractère.</summary>
static partial class CodeBlocks
{
    const string Announcement = "Bloc de code.";
    const string StartFragment = "<!--StartFragment-->";

    // Étiquette que Claude et GitHub affichent juste au-dessus d'un bloc.
    static readonly HashSet<string> Labels = new(StringComparer.OrdinalIgnoreCase)
    {
        "bash", "sh", "shell", "powershell", "console", "csharp", "c#", "javascript", "js", "typescript", "ts", "jsx", "tsx",
        "json", "yaml", "yml", "xml", "html", "css", "sql", "python", "py", "go", "rust", "java", "kotlin", "swift", "php",
        "hcl", "terraform", "dockerfile", "docker", "diff", "markdown", "md", "text", "plaintext", "ini", "toml", "code",
    };

    public static string Announce(string text, string? html)
    {
        var lines = text.Replace("\r\n", "\n").Split('\n').ToList();
        var isCode = new bool[lines.Count];
        var starts = new HashSet<int>();

        MarkFences(lines, isCode, starts);
        if (html is not null)
            MarkHtmlBlocks(lines, isCode, starts, html);

        // Seul du code est sélectionné : c'est donc bien lui qu'il faut lire.
        bool onlyCode = !lines.Where((line, i) => !isCode[i] && line.Any(char.IsLetterOrDigit)).Any();
        if (starts.Count == 0 || onlyCode)
            return string.Join('\n', lines.Where(line => !IsFence(line)));

        var result = new List<string>();
        for (int i = 0; i < lines.Count; i++)
        {
            if (starts.Contains(i))
            {
                RemoveLabel(result);
                result.Add(Announcement);
            }

            if (!isCode[i])
                result.Add(lines[i]);
        }

        return string.Join('\n', result);
    }

    static void MarkFences(List<string> lines, bool[] isCode, HashSet<int> starts)
    {
        int open = -1;
        for (int i = 0; i < lines.Count; i++)
        {
            if (!IsFence(lines[i]))
                continue;

            if (open < 0)
            {
                open = i;
                continue;
            }

            Array.Fill(isCode, true, open, i - open + 1);
            starts.Add(open);
            open = -1;
        }
    }

    // Le texte copié ne dit pas ce qui est du code, mais sa version HTML oui (balises <pre>).
    static void MarkHtmlBlocks(List<string> lines, bool[] isCode, HashSet<int> starts, string html)
    {
        var filled = Enumerable.Range(0, lines.Count)
            .Select(i => (Index: i, Text: Normalize(lines[i])))
            .Where(line => line.Text.Length > 0)
            .ToList();

        int from = 0;
        foreach (var block in ReadBlocks(html))
        {
            for (int at = from; at + block.Count <= filled.Count; at++)
            {
                if (isCode[filled[at].Index] || !block.SequenceEqual(filled.Skip(at).Take(block.Count).Select(line => line.Text)))
                    continue;

                int first = filled[at].Index;
                int last = filled[at + block.Count - 1].Index;
                Array.Fill(isCode, true, first, last - first + 1);
                starts.Add(first);
                from = at + block.Count;
                break;
            }
        }
    }

    static IEnumerable<List<string>> ReadBlocks(string html)
    {
        int start = html.IndexOf(StartFragment, StringComparison.OrdinalIgnoreCase);
        var fragment = start < 0 ? html : html[(start + StartFragment.Length)..];
        foreach (Match match in PreElement().Matches(fragment))
        {
            var content = LineBreak().Replace(match.Groups[1].Value, "\n");
            var block = WebUtility.HtmlDecode(Tag().Replace(content, ""))
                .Split('\n')
                .Select(Normalize)
                .Where(line => line.Length > 0)
                .ToList();

            if (block.Count > 0)
                yield return block;
        }
    }

    static void RemoveLabel(List<string> result)
    {
        int last = result.FindLastIndex(line => line.Trim().Length > 0);
        if (last >= 0 && Labels.Contains(result[last].Trim()))
            result.RemoveRange(last, result.Count - last);
    }

    static bool IsFence(string line) => line.TrimStart().StartsWith("```", StringComparison.Ordinal);

    static string Normalize(string line) => Spaces().Replace(line, " ").Trim();

    [GeneratedRegex(@"<pre\b[^>]*>(.*?)(?:</pre\s*>|$)", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex PreElement();

    [GeneratedRegex(@"<br\b[^>]*>|</(?:div|p|li|tr)\s*>", RegexOptions.IgnoreCase)]
    private static partial Regex LineBreak();

    [GeneratedRegex(@"<[^>]*>")]
    private static partial Regex Tag();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}

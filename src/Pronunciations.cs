using System.Text.RegularExpressions;

namespace Lecto;

/// <summary>Les mots que la voix dit mal, avec la façon de les dire, dans un fichier texte à éditer.</summary>
sealed class Pronunciations
{
    static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Lecto", "prononciations.txt");

    const string Template = """
        # Un mot par ligne : le mot écrit = ce que Lecto doit dire.
        # Les lignes qui commencent par # ne comptent pas. Enregistre, et c'est pris en compte à la lecture suivante.
        #
        # Exemples, à activer en enlevant le # :
        # GitHub = guite heub
        # Azure = ajure

        """;

    readonly Dictionary<string, string> words;
    readonly Regex? pattern;

    Pronunciations(Dictionary<string, string> words)
    {
        this.words = words;
        if (words.Count == 0)
            return;

        // Le plus long d'abord, pour que « GitHub Actions » passe avant « GitHub ».
        var alternatives = words.Keys.OrderByDescending(word => word.Length).Select(Regex.Escape);
        pattern = new Regex($@"(?<![\p{{L}}\p{{N}}_])(?:{string.Join('|', alternatives)})(?![\p{{L}}\p{{N}}_])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    public static Pronunciations Parse(IEnumerable<string> lines)
    {
        var words = new Dictionary<string, string>(StringComparer.InvariantCultureIgnoreCase);
        foreach (var line in lines)
        {
            int equal = line.IndexOf('=');
            if (equal < 0 || line.TrimStart().StartsWith('#'))
                continue;

            var word = line[..equal].Trim();
            if (word.Length > 0)
                words[word] = line[(equal + 1)..].Trim();
        }

        return new Pronunciations(words);
    }

    public static Pronunciations Load()
    {
        try
        {
            return Parse(File.Exists(FilePath) ? File.ReadAllLines(FilePath) : []);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Write($"Prononciations illisibles : {ex.Message}");
            return Parse([]);
        }
    }

    public string Apply(string text) => pattern is null ? text : pattern.Replace(text, match => words[match.Value]);

    /// <summary>Crée le fichier avec son mode d'emploi s'il n'existe pas, et rend son chemin.</summary>
    public static string EnsureFile()
    {
        if (!File.Exists(FilePath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, Template.ReplaceLineEndings());
        }

        return FilePath;
    }
}

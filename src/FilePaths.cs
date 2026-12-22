using System.Text.RegularExpressions;

namespace Lecto;

/// <summary>Ne garde que le nom du fichier ou du dossier, à la place du chemin entier.</summary>
static partial class FilePaths
{
    public static string Shorten(string line) => Path().Replace(line, match =>
    {
        var name = match.Groups["path"].Value.Split('\\', '/').LastOrDefault(part => part.Trim('.').Length > 0);
        return name ?? match.Value;
    });

    // Dans l'ordre : C:\..., %APPDATA%\..., ~/..., ./... ; puis src\Reader.cs ; puis /usr/bin/env ;
    // puis src/Reader.cs, avec une extension pour laisser tranquilles « et/ou » et « 22/12/2026 ».
    // Un numéro de ligne collé au bout (Reader.cs:42) part avec le chemin.
    [GeneratedRegex("""
        (?<![\w/\\.])
        (?<path>
            [A-Za-z]:[\\/](?:[^\\/:*?"<>|\r\n]{1,60}[\\/])*[\w.\-+@$%{}~]+[\\/]?
          | (?:%\w+%|\$env:\w+|~|\.{1,2})[\\/](?:[\w.\-+@$%{}~]+[\\/])*[\w.\-+@$%{}~]+[\\/]?
          | [\w.\-+@$%{}~]+(?:\\[\w.\-+@$%{}~]+)+\\?
          | /(?:[\w.\-+@$%{}~]+/)+[\w.\-+@$%{}~]+/?
          | [\w.\-+@$%{}~]+(?:/[\w.\-+@$%{}~]+)*/[\w.\-+@$%{}~]*\.[A-Za-z][A-Za-z0-9]{0,7}\b
        )
        (?::\d+(?:[:\-]\d+)?)?
        """, RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex Path();
}

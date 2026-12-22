namespace Lecto.Tests;

public class TextCleanerTests
{
    [Theory]
    [InlineData("## Un titre", "Un titre.")]
    [InlineData("- Une puce", "Une puce.")]
    [InlineData("Du **gras** et du `code`", "Du gras et du code.")]
    [InlineData("Déjà fini !", "Déjà fini !")]
    [InlineData("| Nom | Prix |", "Nom , Prix.")]
    [InlineData("Voir https://github.com/Affy657/lecto ici", "Voir ici.")]
    [InlineData("Première\r\n\r\n---\r\nDeuxième", "Première. Deuxième.")]
    [InlineData("   \n***\n", "")]
    public void Retire_la_mise_en_forme(string text, string expected) =>
        Assert.Equal(expected, TextCleaner.ForSpeech(text));

    [Theory]
    [InlineData(@"Ouvre C:\dev\lis-moi\src\Reader.cs maintenant", "Ouvre Reader.cs maintenant.")]
    [InlineData(@"Le dossier C:\dev\lis-moi.", "Le dossier lis-moi.")]
    [InlineData(@"C:\Program Files\Docker\docker.exe", "docker.exe.")]
    [InlineData(@"De C:\dev\a vers D:\sauvegarde\b", "De a vers b.")]
    [InlineData(@"Journal : %LOCALAPPDATA%\Lecto\lecto.log", "Journal : lecto.log.")]
    [InlineData(@"Lance scripts\install.ps1", "Lance install.ps1.")]
    [InlineData("Dans src/Reader.cs:42, la pause", "Dans Reader.cs, la pause.")]
    [InlineData("Dans /usr/local/bin/lecto", "Dans lecto.")]
    [InlineData("Dans ~/.claude/CLAUDE.md", "Dans CLAUDE.md.")]
    public void Ne_garde_que_le_nom_du_fichier(string text, string expected) =>
        Assert.Equal(expected, TextCleaner.ForSpeech(text));

    [Theory]
    [InlineData("Le 22/12/2026 et/ou demain.")]
    [InlineData("Ouvert 24/7, 3 km/h.")]
    [InlineData("Lecture/écriture en HTML/CSS.")]
    [InlineData("Le dépôt Affy657/lecto.")]
    [InlineData("Il est 14:30, ratio 16:9.")]
    public void Laisse_le_texte_normal_tranquille(string text) =>
        Assert.Equal(text, TextCleaner.ForSpeech(text));
}

namespace Lecto.Tests;

public class PronunciationsTests
{
    static string Apply(string text, params string[] lines) => Pronunciations.Parse(lines).Apply(text);

    [Fact]
    public void Remplace_le_mot_entier_sans_tenir_compte_des_majuscules() =>
        Assert.Equal("guite heub, mais pas GitHubs.", Apply("github, mais pas GitHubs.", "GitHub = guite heub"));

    [Fact]
    public void Prend_le_plus_long_d_abord() =>
        Assert.Equal("les actions", Apply("GitHub Actions", "GitHub = guite heub", "GitHub Actions = les actions"));

    [Fact]
    public void Accepte_les_symboles() =>
        Assert.Equal("ci charpe et dotte nette", Apply("C# et .NET", "C# = ci charpe", ".NET = dotte nette"));

    [Fact]
    public void Ignore_les_commentaires_et_les_lignes_incompletes() =>
        Assert.Equal("Azure", Apply("Azure", "# Azure = ajure", "Azure", " = rien", ""));
}

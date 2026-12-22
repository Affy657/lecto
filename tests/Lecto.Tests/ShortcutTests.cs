using System.Windows.Forms;

namespace Lecto.Tests;

public class ShortcutTests
{
    [Fact]
    public void S_enregistre_et_se_relit()
    {
        var shortcut = new Shortcut(Modifiers.Win | Modifiers.Alt, Keys.Space);

        Assert.Equal("Win+Alt+Space", shortcut.ToString());
        Assert.Equal(shortcut, Shortcut.Parse("Win+Alt+Space"));
        Assert.Equal("Win + Alt + Espace", shortcut.Label);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Ctrl+C")]
    [InlineData("Alt+F4")]
    [InlineData("Ctrl+Alt")]
    [InlineData("Ctrl+Alt+Nimporte")]
    public void Refuse_ce_qui_generait_les_autres_applis(string? text) => Assert.Null(Shortcut.Parse(text));

    [Fact]
    public void Les_raccourcis_par_defaut_sont_valables()
    {
        Assert.True(Settings.DefaultRead.IsAllowed);
        Assert.True(Settings.DefaultRepeat.IsAllowed);
        Assert.Equal("Win + Alt + Retour arrière", Settings.DefaultRepeat.Label);
    }
}

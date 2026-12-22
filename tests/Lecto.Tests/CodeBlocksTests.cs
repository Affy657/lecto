namespace Lecto.Tests;

public class CodeBlocksTests
{
    [Fact]
    public void Annonce_un_bloc_entre_accents_graves()
    {
        const string text = "Avant.\n```csharp\nvar x = 1;\n\nvar y = 2;\n```\nAprès.";

        Assert.Equal("Avant.\nBloc de code.\nAprès.", CodeBlocks.Announce(text, null));
    }

    [Fact]
    public void Ne_perd_rien_si_le_bloc_n_est_pas_ferme()
    {
        Assert.Equal("Avant.\nLa suite.", CodeBlocks.Announce("Avant.\n```\nLa suite.", null));
    }

    [Fact]
    public void Reconnait_le_code_grace_au_html()
    {
        const string text = "Lance ceci :\r\n\r\npowershell\r\nif (a < b) {\r\n    git   push\r\n}\r\n\r\nPuis attends.";
        const string html = """
            <html><body><!--StartFragment--><p>Lance ceci :</p><div>powershell</div>
            <pre class="code-block__code"><code><span>if (a &lt; b) {</span>
                <span>git&nbsp;&nbsp;push</span>
            }</code></pre><p>Puis attends.</p><!--EndFragment--></body></html>
            """;

        Assert.Equal("Lance ceci :\n\nBloc de code.\n\nPuis attends.", CodeBlocks.Announce(text, html));
    }

    [Fact]
    public void Annonce_chaque_bloc_a_sa_place()
    {
        const string text = "Un\ngit pull\nDeux\ngit push\nTrois";
        const string html = "<p>Un</p><pre>git pull</pre><p>Deux</p><pre>git push</pre><p>Trois</p>";

        Assert.Equal("Un\nBloc de code.\nDeux\nBloc de code.\nTrois", CodeBlocks.Announce(text, html));
    }

    [Fact]
    public void Lit_le_code_quand_il_est_seul_selectionne()
    {
        Assert.Equal("git push", CodeBlocks.Announce("git push", "<pre><code>git push</code></pre>"));
        Assert.Equal("git push", CodeBlocks.Announce("```\ngit push\n```", null));
    }

    [Fact]
    public void Laisse_le_texte_si_le_html_ne_correspond_pas()
    {
        Assert.Equal("Bonjour.\nAu revoir.", CodeBlocks.Announce("Bonjour.\nAu revoir.", "<pre>autre chose</pre>"));
    }
}

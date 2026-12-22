namespace Lecto.Tests;

public class ChunkerTests
{
    [Fact]
    public void Un_texte_vide_ne_donne_aucun_morceau() => Assert.Empty(Chunker.Split(""));

    [Fact]
    public void Repere_le_debut_de_chaque_phrase()
    {
        var chunk = Assert.Single(Chunker.Split("Une phrase. Une autre ! La fin ?"));

        Assert.Equal(["Une phrase. ", "Une autre ! ", "La fin ?"], Sentences(chunk));
    }

    [Fact]
    public void Commence_par_un_morceau_court_sans_rien_perdre()
    {
        var text = string.Join(' ', Enumerable.Range(1, 60).Select(i => $"Voici la phrase numéro {i}."));

        var chunks = Chunker.Split(text);

        Assert.Equal(text, string.Join(' ', chunks.Select(chunk => chunk.Text)));
        Assert.True(chunks[0].Text.Length <= 120);
        Assert.All(chunks, chunk => Assert.True(chunk.Text.Length <= 400));
        Assert.All(chunks, chunk => Assert.All(Sentences(chunk), sentence => Assert.StartsWith("Voici", sentence)));
    }

    [Fact]
    public void Garde_entiere_une_phrase_trop_longue()
    {
        var text = new string('a', 900) + ".";

        Assert.Equal(text, Assert.Single(Chunker.Split(text)).Text);
    }

    static List<string> Sentences(Chunk chunk) =>
        chunk.Sentences
            .Select((start, i) => chunk.Text[start..(i + 1 < chunk.Sentences.Count ? chunk.Sentences[i + 1] : chunk.Text.Length)])
            .ToList();
}

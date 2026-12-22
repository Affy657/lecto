namespace Lecto.Tests;

public class AudioTests
{
    static readonly Audio ThreeSentences = new([], "audio/wav", 1, [Seconds(0), Seconds(4), Seconds(9)]);

    [Theory]
    [InlineData(7, 4)]    // en pleine deuxième phrase : elle recommence
    [InlineData(4.5, 0)]  // elle vient de commencer : on remonte d'une phrase
    [InlineData(30, 9)]
    [InlineData(2, 0)]
    public void Relit_la_bonne_phrase(double position, double expected) =>
        Assert.Equal(Seconds(expected), ThreeSentences.RepeatFrom(Seconds(position)));

    [Fact]
    public void Remonte_au_morceau_precedent_depuis_le_tout_debut() =>
        Assert.Null(ThreeSentences.RepeatFrom(Seconds(1)));

    [Fact]
    public void Place_les_phrases_sur_les_reperes_de_la_voix()
    {
        var chunk = new Chunk("Un mot. Deux mots.", [0, 8]);

        var times = Audio.Locate(chunk, [new(0, Seconds(0.1)), new(3, Seconds(0.5)), new(8, Seconds(1.2)), new(13, Seconds(1.6))]);

        Assert.Equal([0, 1140], times.Select(time => Math.Round(time.TotalMilliseconds)));
    }

    [Fact]
    public void Sans_repere_seul_le_debut_est_connu() =>
        Assert.Equal([TimeSpan.Zero], Audio.Locate(new Chunk("Un mot. Deux mots.", [0, 8]), []));

    static TimeSpan Seconds(double value) => TimeSpan.FromSeconds(value);
}

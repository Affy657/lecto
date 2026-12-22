namespace Lecto;

/// <summary>Le son d'un morceau, sa vitesse, et le moment où commence chacune de ses phrases.</summary>
sealed record Audio(byte[] Data, string ContentType, double Speed, IReadOnlyList<TimeSpan> Sentences)
{
    /// <summary>Un mot repéré par la voix : sa place dans le texte et dans le son.</summary>
    public readonly record struct Mark(int Position, TimeSpan Time);

    /// <summary>En dessous de ce délai, « relire » vise la phrase d'avant plutôt que celle qui commence.</summary>
    static readonly TimeSpan JustStarted = TimeSpan.FromSeconds(1.5);

    // Un léger recul pour ne pas couper l'attaque du premier mot.
    static readonly TimeSpan Lead = TimeSpan.FromMilliseconds(60);

    public static IReadOnlyList<TimeSpan> Locate(Chunk chunk, IReadOnlyList<Mark> marks)
    {
        var times = new List<TimeSpan> { TimeSpan.Zero };
        foreach (int start in chunk.Sentences.Skip(1))
        {
            foreach (var mark in marks)
            {
                if (mark.Position < start)
                    continue;

                if (mark.Time - Lead > times[^1])
                    times.Add(mark.Time - Lead);

                break;
            }
        }

        return times;
    }

    /// <summary>Où reprendre pour relire, ou null s'il faut remonter au morceau précédent.</summary>
    public TimeSpan? RepeatFrom(TimeSpan position)
    {
        int sentence = 0;
        while (sentence + 1 < Sentences.Count && Sentences[sentence + 1] <= position)
            sentence++;

        if (position - Sentences[sentence] < JustStarted)
            sentence--;

        return sentence >= 0 ? Sentences[sentence] : null;
    }
}

using System.Text;
using System.Text.RegularExpressions;

namespace Lecto;

/// <summary>Un morceau de texte à lire, et l'endroit où commence chacune de ses phrases.</summary>
sealed record Chunk(string Text, IReadOnlyList<int> Sentences);

static partial class Chunker
{
    const int FirstChunkLength = 120;
    const int ChunkLength = 400;

    public static List<Chunk> Split(string text)
    {
        var chunks = new List<Chunk>();
        var current = new StringBuilder();
        var sentences = new List<int>();

        void Close()
        {
            if (current.Length == 0)
                return;

            chunks.Add(new Chunk(current.ToString(), sentences.ToArray()));
            current.Clear();
            sentences.Clear();
        }

        foreach (var sentence in SentenceEnd().Split(text))
        {
            if (sentence.Length == 0)
                continue;

            int limit = chunks.Count == 0 ? FirstChunkLength : ChunkLength;
            if (current.Length > 0 && current.Length + sentence.Length + 1 > limit)
                Close();

            if (current.Length > 0)
                current.Append(' ');

            sentences.Add(current.Length);
            current.Append(sentence);
        }

        Close();
        return chunks;
    }

    [GeneratedRegex(@"(?<=[.!?…:;])\s+")]
    private static partial Regex SentenceEnd();
}

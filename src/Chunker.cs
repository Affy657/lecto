using System.Text;
using System.Text.RegularExpressions;

namespace LisMoi;

static partial class Chunker
{
    const int FirstChunkLength = 120;
    const int ChunkLength = 400;

    public static List<string> Split(string text)
    {
        var chunks = new List<string>();
        var current = new StringBuilder();

        foreach (var sentence in SentenceEnd().Split(text))
        {
            if (sentence.Length == 0)
                continue;

            int limit = chunks.Count == 0 ? FirstChunkLength : ChunkLength;
            if (current.Length > 0 && current.Length + sentence.Length + 1 > limit)
            {
                chunks.Add(current.ToString());
                current.Clear();
            }

            if (current.Length > 0)
                current.Append(' ');

            current.Append(sentence);
        }

        if (current.Length > 0)
            chunks.Add(current.ToString());

        return chunks;
    }

    [GeneratedRegex(@"(?<=[.!?…:;])\s+")]
    private static partial Regex SentenceEnd();
}

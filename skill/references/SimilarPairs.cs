// Finds every pair within maxDistance edits by comparing only likely candidates, and misses none.
// Why it is exact: cut a text into maxDistance + 1 pieces. That many edits cannot touch every piece, so at
// least one survives intact in the other text, shifted by at most maxDistance positions.
// Costs maxDistance + 1 index entries per text. Worst case is still every pair, when most texts share a piece. Texts must already be normalized.
public static class SimilarPairs
{
    public static List<(int First, int Second, int Distance)> Find(IReadOnlyList<string> texts, int maxDistance)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxDistance);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maxDistance, 10); // past this, pieces prune almost nothing
        var pieces = maxDistance + 1;
        var index = new Dictionary<(int Length, int Piece, string Text), List<int>>();
        var pairs = new List<(int, int, int)>();
        var candidates = new HashSet<int>();

        for (var i = 0; i < texts.Count; i++)
        {
            var text = texts[i];
            candidates.Clear();
            for (var length = Math.Max(0, text.Length - maxDistance); length <= text.Length + maxDistance; length++)
                for (var piece = 0; piece < pieces; piece++)
                {
                    var (start, size) = Bounds(length, piece, pieces);
                    var last = Math.Min(text.Length - size, start + maxDistance);
                    for (var at = Math.Max(0, start - maxDistance); at <= last; at++)
                        if (index.TryGetValue((length, piece, text.Substring(at, size)), out var found))
                            candidates.UnionWith(found);
                }

            foreach (var j in candidates)
            {
                var distance = EditDistance.Bounded(texts[j], text, maxDistance);
                if (distance <= maxDistance) pairs.Add((j, i, distance));
            }

            for (var piece = 0; piece < pieces; piece++)
            {
                var (start, size) = Bounds(text.Length, piece, pieces);
                var key = (text.Length, piece, text.Substring(start, size));
                if (!index.TryGetValue(key, out var ids)) index[key] = ids = [];
                ids.Add(i);
            }
        }

        return pairs;
    }

    private static (int Start, int Size) Bounds(int length, int piece, int pieces)
    {
        var start = length * piece / pieces;
        return (start, length * (piece + 1) / pieces - start);
    }
}

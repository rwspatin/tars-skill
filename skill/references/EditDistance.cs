public static class EditDistance
{
    // Returns the Levenshtein distance, or max + 1 as soon as it is known to exceed max.
    public static int Bounded(ReadOnlySpan<char> a, ReadOnlySpan<char> b, int max)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(max);
        if (a.Length > b.Length) { var t = a; a = b; b = t; }
        max = Math.Min(max, b.Length); // the distance never exceeds the longer length
        if (b.Length - a.Length > max) return max + 1;

        var prefix = a.CommonPrefixLength(b);
        a = a[prefix..];
        b = b[prefix..];
        while (a.Length > 0 && a[^1] == b[^1]) { a = a[..^1]; b = b[..^1]; }
        if (a.Length == 0) return b.Length;

        Span<int> row = a.Length < 128 ? stackalloc int[a.Length + 1] : new int[a.Length + 1];
        for (var j = 0; j < row.Length; j++) row[j] = j;

        for (var i = 1; i <= b.Length; i++)
        {
            // Cells further than max from the diagonal can only hold values above max.
            var from = Math.Max(1, i - max);
            var to = Math.Min(a.Length, i + max);
            var diagonal = row[from - 1];
            row[from - 1] = from == 1 ? i : max + 1;
            var best = row[from - 1];

            for (var j = from; j <= to; j++)
            {
                var above = j == i + max ? max + 1 : row[j];
                var cost = a[j - 1] == b[i - 1] ? diagonal : 1 + Math.Min(diagonal, Math.Min(above, row[j - 1]));
                diagonal = row[j];
                row[j] = cost;
                best = Math.Min(best, cost);
            }
            if (best > max) return max + 1;
        }
        return Math.Min(row[a.Length], max + 1);
    }
}

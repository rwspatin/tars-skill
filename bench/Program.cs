// Reproduces the numbers quoted in skill/references.
//   dotnet run -c Release             fuzz check, then benchmarks
//   dotnet run -c Release -- --check  fuzz check only
using System.Collections.Frozen;
using System.Diagnostics;
using System.Text.RegularExpressions;

var random = new Random(1);

var mismatches = Fuzz(pairs: 400_000, maxLength: 14, alphabet: 3, limits: [0, 1, 2, 3, 4, 5, int.MaxValue])
               + Fuzz(pairs: 2_000, maxLength: 300, alphabet: 4, limits: [5, 100, 150, 400]);
Console.WriteLine($"EditDistance mismatches against the full matrix: {mismatches}");
var joinMismatches = FuzzPairs(rounds: 4_000);
Console.WriteLine($"SimilarPairs mismatches against comparing every pair: {joinMismatches}");
if (mismatches + joinMismatches > 0) return 1;
if (args.Contains("--check")) return 0;

foreach (var length in new[] { 12, 200 })
{
    var pairs = Enumerable.Range(0, 256).Select(_ => (A: Text(length, 26), B: Text(length, 26))).ToArray();
    var iterations = length == 12 ? 200_000 : 4_000;
    var i = 0;
    Measure($"len {length} full matrix", iterations, () => { var (a, b) = pairs[i++ & 255]; return Reference.FullMatrix(a, b); });
    Measure($"len {length} one row", iterations, () => { var (a, b) = pairs[i++ & 255]; return Reference.OneRow(a, b); });
    Measure($"len {length} bounded, k=2", iterations, () => { var (a, b) = pairs[i++ & 255]; return EditDistance.Bounded(a, b, 2); });
}

foreach (var n in new[] { 3_000, 60_000 })
{
    var names = Names(n);
    var clock = Stopwatch.StartNew();
    var found = SimilarPairs.Find(names, 2).Count;
    Console.WriteLine($"{n} names, SimilarPairs k=2: {clock.Elapsed.TotalSeconds:F2} s, {found} pairs");
    clock.Restart();
    found = EveryPair(names, 2).Count;
    Console.WriteLine($"{n} names, every pair + bounded k=2: {clock.Elapsed.TotalSeconds:F2} s, {found} pairs");
}

const string slug = "formacao-de-catequistas-2026";
Measure("new Regex per call", 20_000, () => new Regex(Slugs.Pattern).IsMatch(slug) ? 1 : 0);
Measure("new Regex(Compiled) per call", 300, () => new Regex(Slugs.Pattern, RegexOptions.Compiled).IsMatch(slug) ? 1 : 0);
Measure("Regex.IsMatch static", 200_000, () => Regex.IsMatch(slug, Slugs.Pattern) ? 1 : 0);
Measure("static readonly Compiled", 200_000, () => Slugs.Compiled.IsMatch(slug) ? 1 : 0);
Measure("GeneratedRegex", 200_000, () => Slugs.Generated().IsMatch(slug) ? 1 : 0);
Measure("hand-written loop", 200_000, () => Slugs.Loop(slug) ? 1 : 0);

var keys = Enumerable.Range(0, 1_000).Select(n => $"key-{n * 7919}").ToArray();
Measure("build Dictionary, 1000", 2_000, () => keys.ToDictionary(k => k).Count);
Measure("build FrozenDictionary, 1000", 400, () => keys.ToFrozenDictionary(k => k).Count);

foreach (var n in new[] { 4, 8, 16, 64 })
{
    var list = keys.Take(n).ToList();
    var set = list.ToHashSet();
    var i = 0;
    Measure($"List.Contains, n={n}", 300_000, () => list.Contains(list[i++ % n]) ? 1 : 0);
    Measure($"HashSet.Contains, n={n}", 300_000, () => set.Contains(list[i++ % n]) ? 1 : 0);
}
return 0;

List<(int, int, int)> EveryPair(IReadOnlyList<string> texts, int max)
{
    var pairs = new List<(int, int, int)>();
    for (var i = 0; i < texts.Count; i++)
        for (var j = 0; j < i; j++)
            if (EditDistance.Bounded(texts[j], texts[i], max) is var d && d <= max) pairs.Add((j, i, d));
    return pairs;
}

int FuzzPairs(int rounds)
{
    var wrong = 0;
    for (var n = 0; n < rounds; n++)
    {
        var texts = Enumerable.Range(0, 30).Select(_ => Text(random.Next(12), 2)).ToArray();
        var max = n % 5;
        if (!SimilarPairs.Find(texts, max).Order().SequenceEqual(EveryPair(texts, max).Order())) wrong++;

        // Longer texts at every supported distance. Random ones are never this close, so edit copies of one text.
        var original = Text(random.Next(20, 60), 4);
        max = n % 11;
        texts = Enumerable.Range(0, 12).Select(_ => Edited(original, random.Next(max + 2))).ToArray();
        if (!SimilarPairs.Find(texts, max).Order().SequenceEqual(EveryPair(texts, max).Order())) wrong++;
    }
    return wrong;
}

string Edited(string text, int edits)
{
    for (var n = 0; n < edits; n++)
    {
        var at = random.Next(text.Length);
        text = random.Next(3) switch
        {
            0 => text.Remove(at, 1),
            1 => text.Insert(at, Text(1, 4)),
            _ => text.Remove(at, 1).Insert(at, Text(1, 4)),
        };
    }
    return text;
}

// Four words from small lists, like real names: many texts share whole words. 5% are typos of an earlier one.
string[] Names(int count)
{
    var words = Enumerable.Range(0, 65).Select(_ => Text(random.Next(4, 11), 26)).ToArray();
    var names = new string[count];
    for (var i = 0; i < count; i++)
        names[i] = i > 0 && random.Next(20) == 0
            ? names[random.Next(i)].Remove(random.Next(8), 1)
            : string.Join(' ', words[random.Next(25)], words[random.Next(25, 65)], words[random.Next(25, 65)], words[random.Next(25, 65)]);
    return names;
}

string Text(int length, int alphabet)
{
    var chars = new char[length];
    for (var i = 0; i < length; i++) chars[i] = (char)('a' + random.Next(alphabet));
    return new string(chars);
}

int Fuzz(int pairs, int maxLength, int alphabet, int[] limits)
{
    var wrong = 0;
    for (var n = 0; n < pairs; n++)
    {
        string a = Text(random.Next(maxLength), alphabet), b = Text(random.Next(maxLength), alphabet);
        var expected = Reference.FullMatrix(a, b);
        if (Reference.OneRow(a, b) != expected) wrong++;
        foreach (var limit in limits)
        {
            var actual = EditDistance.Bounded(a, b, limit);
            if (expected <= limit ? actual != expected : actual <= limit) wrong++;
        }
    }
    return wrong;
}

static void Measure(string name, int iterations, Func<int> run)
{
    // Rounds with pauses let tiered JIT finish before timing.
    for (var round = 0; round < 6; round++)
    {
        for (var i = 0; i < iterations / 4; i++) run();
        Thread.Sleep(60);
    }

    var best = double.MaxValue;
    long bytes = 0;
    for (var round = 0; round < 5; round++)
    {
        var before = GC.GetAllocatedBytesForCurrentThread();
        var watch = Stopwatch.StartNew();
        for (var i = 0; i < iterations; i++) run();
        best = Math.Min(best, watch.Elapsed.TotalNanoseconds / iterations);
        bytes = (GC.GetAllocatedBytesForCurrentThread() - before) / iterations;
    }
    Console.WriteLine(FormattableString.Invariant($"{name,-32}{best,12:F1} ns {bytes,8} B"));
}

static class Reference
{
    public static int FullMatrix(string a, string b)
    {
        var d = new int[a.Length + 1, b.Length + 1];
        for (var i = 0; i <= a.Length; i++) d[i, 0] = i;
        for (var j = 0; j <= b.Length; j++) d[0, j] = j;
        for (var i = 1; i <= a.Length; i++)
            for (var j = 1; j <= b.Length; j++)
                d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
        return d[a.Length, b.Length];
    }

    public static int OneRow(string a, string b)
    {
        if (a.Length > b.Length) (a, b) = (b, a);
        Span<int> row = a.Length < 256 ? stackalloc int[a.Length + 1] : new int[a.Length + 1];
        for (var j = 0; j < row.Length; j++) row[j] = j;
        for (var i = 1; i <= b.Length; i++)
        {
            var diagonal = row[0];
            row[0] = i;
            for (var j = 1; j <= a.Length; j++)
            {
                var cost = a[j - 1] == b[i - 1] ? diagonal : 1 + Math.Min(diagonal, Math.Min(row[j], row[j - 1]));
                diagonal = row[j];
                row[j] = cost;
            }
        }
        return row[a.Length];
    }
}

static partial class Slugs
{
    public const string Pattern = @"\A[a-z0-9]+(?:-[a-z0-9]+)*\z";
    public static readonly Regex Compiled = new(Pattern, RegexOptions.Compiled);

    [GeneratedRegex(Pattern)]
    public static partial Regex Generated();

    public static bool Loop(string s)
    {
        if (s.Length == 0 || s[0] == '-' || s[^1] == '-') return false;
        for (var i = 0; i < s.Length; i++)
        {
            if (s[i] == '-') { if (s[i - 1] == '-') return false; }
            else if (!char.IsAsciiLetterLower(s[i]) && !char.IsAsciiDigit(s[i])) return false;
        }
        return true;
    }
}

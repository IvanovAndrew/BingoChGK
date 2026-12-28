namespace Bingo.Domain;

public static class FuzzyMatcher
{
    public static IReadOnlyList<BingoId> FindClosest(
        string query, IEnumerable<(BingoId Id, string Text)> candidates, int limit = 5)
    {
        var normalized = Normalize(query);
        var maxDistance = MaxDistance(normalized.Length);

        return candidates
            .Select(c => (c.Id, Distance: Distance(normalized, Normalize(c.Text), maxDistance)))
            .Where(c => c.Distance <= maxDistance)
            .GroupBy(c => c.Id)
            .Select(g => (Id: g.Key, Distance: g.Min(c => c.Distance)))
            .OrderBy(c => c.Distance)
            .Take(limit)
            .Select(c => c.Id)
            .ToList();
    }

    private static string Normalize(string text) =>
        string.Join(' ', text.ToLowerInvariant()
            .Replace('ё', 'е')
            .Split([' ', '-', '"', '«', '»'], StringSplitOptions.RemoveEmptyEntries));

    // Short words allow fewer typos, otherwise everything matches everything
    private static int MaxDistance(int length) => length switch
    {
        <= 2 => 0,
        <= 5 => 1,
        <= 10 => 2,
        _ => 3
    };

    // Damerau-Levenshtein: a swap of neighbouring letters counts as one typo
    private static int Distance(string a, string b, int max)
    {
        if (Math.Abs(a.Length - b.Length) > max) return max + 1;

        var d = new int[a.Length + 1, b.Length + 1];
        for (var i = 0; i <= a.Length; i++) d[i, 0] = i;
        for (var j = 0; j <= b.Length; j++) d[0, j] = j;

        var previousMin = 0;
        for (var i = 1; i <= a.Length; i++)
        {
            var rowMin = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + cost);

                if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1])
                    d[i, j] = Math.Min(d[i, j], d[i - 2, j - 2] + 1);

                rowMin = Math.Min(rowMin, d[i, j]);
            }

            if (rowMin > max && previousMin > max) return max + 1;
            previousMin = rowMin;
        }

        return d[a.Length, b.Length];
    }
}

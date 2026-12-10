namespace Anybyte.Servises;

public static class SearchTypoMatcher
{
    // Mapped to SQL on PostgreSQL and registered as a deterministic SQLite scalar function.
    public static bool Matches(string word, string text)
    {
        if (word.Length is < 4 or > 64) return false;
        var limit = word.Length >= 5 ? 2 : 1;
        foreach (var candidate in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (candidate.Length > 64 || Math.Abs(candidate.Length - word.Length) > limit) continue;
            var previous = Enumerable.Range(0, candidate.Length + 1).ToArray();
            var current = new int[candidate.Length + 1];
            for (var i = 1; i <= word.Length; i++)
            {
                current[0] = i;
                for (var j = 1; j <= candidate.Length; j++)
                    current[j] = Math.Min(Math.Min(previous[j] + 1, current[j - 1] + 1), previous[j - 1] + (word[i - 1] == candidate[j - 1] ? 0 : 1));
                (previous, current) = (current, previous);
            }
            if (previous[candidate.Length] <= limit) return true;
        }
        return false;
    }
}

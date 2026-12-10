using Anybyte.Contracts;
namespace Anybyte.Servises;

public static class CodeCitationResolver
{
    public static CodeCitation? Resolve(CodeChunk chunk, string? quote, int start, int end)
    {
        quote = quote?.Replace("\r\n", "\n").Trim();
        if (string.IsNullOrWhiteSpace(quote) || quote.Length < 5 || quote.Length > 6000 || quote.Contains("[REDACTED")) return null;
        var lines = chunk.Content.Split('\n');
        if (start >= chunk.StartLine && end <= chunk.EndLine && start <= end && end - start <= 11)
        {
            var actual = string.Join('\n', lines.Skip(start - chunk.StartLine).Take(end - start + 1));
            if (actual.Contains(quote, StringComparison.Ordinal)) return new(start, end, actual);
        }
        // A model's line arithmetic is not evidence. Resolve a unique, literal quote ourselves.
        // Unknown chunk IDs and invented/ambiguous quotes are still rejected.
        var offset = chunk.Content.IndexOf(quote, StringComparison.Ordinal);
        if (offset < 0 || chunk.Content.IndexOf(quote, offset + 1, StringComparison.Ordinal) >= 0) return null;
        start = chunk.StartLine + chunk.Content.AsSpan(0, offset).Count('\n');
        end = start + quote.AsSpan().Count('\n');
        if (end > chunk.EndLine || end - start > 11) return null;
        return new(start, end, string.Join('\n', lines.Skip(start - chunk.StartLine).Take(end - start + 1)));
    }
}

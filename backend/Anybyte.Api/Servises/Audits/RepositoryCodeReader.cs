using Anybyte.Contracts;
using Anybyte.Configuration;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace Anybyte.Servises;

public static class RepositoryCodeReader
{
    private static readonly HashSet<string> SourceExtensions = new(StringComparer.OrdinalIgnoreCase)
    { ".cs", ".ts", ".tsx", ".js", ".jsx", ".mjs", ".cjs", ".py", ".go", ".rs", ".java", ".kt", ".php", ".rb", ".vue", ".svelte", ".swift", ".sql", ".html", ".css", ".scss", ".csproj", ".props", ".toml", ".yml", ".yaml", ".graphql", ".prisma" };
    private static readonly HashSet<string> Manifests = new(StringComparer.OrdinalIgnoreCase)
    { "package.json", "requirements.txt", "dockerfile", "go.mod", "readme.md", "readme", "license" };
    private static bool Excluded(string path)
    {
        var parts = path.ToLowerInvariant().Split('/');
        var name = parts[^1];
        return parts.Any(x => x is "node_modules" or ".git" or "vendor" or "dist" or "build" or "bin" or "obj" or "coverage" or "__pycache__" or ".next" or "secrets" or "credentials")
            || name.StartsWith(".env") || name.StartsWith("appsettings") || name.Contains("credentials")
            || name.EndsWith(".pem") || name.EndsWith(".key") || name.EndsWith(".pfx") || name.EndsWith(".p12")
            || name.EndsWith(".lock") || name.EndsWith("-lock.json") || name.EndsWith(".min.js") || name.EndsWith(".min.css")
            || name.StartsWith("id_rsa") || name.StartsWith("id_ed25519") || name.Contains(".generated.") || name.EndsWith(".g.cs");
    }

    public static CodeAuditInput Read(byte[] data, AiAuditOptions options)
    {
        RepositoryInspector.Inspect(data); // Same ZIP path, symlink and decompression limits as static inspection.
        using var stream = new MemoryStream(data);
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
        var entries = zip.Entries.Where(x => !x.FullName.EndsWith('/')).ToArray();
        var root = entries.Length > 0 && entries.All(x => x.FullName.Contains('/') && x.FullName.Split('/')[0] == entries[0].FullName.Split('/')[0])
            ? entries[0].FullName.Split('/')[0] + "/" : "";
        string PathOf(ZipArchiveEntry e) => e.FullName.Replace('\\', '/')[root.Length..];
        var candidates = entries.Where(e => !Excluded(PathOf(e)) && e.Length <= 256000 && e.Length > 0
            && (SourceExtensions.Contains(Path.GetExtension(e.Name)) || Manifests.Contains(e.Name)))
            .OrderBy(e => Priority(PathOf(e))).ThenBy(e => PathOf(e), StringComparer.Ordinal).ToArray();
        var chunks = new List<CodeChunk>();
        var chars = 0;
        var redacted = 0;
        var truncated = 0;
        var seenPaths = new HashSet<string>(StringComparer.Ordinal);
        var selected = candidates.Take(120).ToArray();
        foreach (var e in selected)
        {
            var path = PathOf(e);
            if (path.Length > 240 || path.Any(char.IsControl) || !seenPaths.Add(path)) continue;
            using var reader = new StreamReader(e.Open(), new UTF8Encoding(false, true), detectEncodingFromByteOrderMarks: true);
            string content;
            try { content = reader.ReadToEnd(); } catch (DecoderFallbackException) { continue; }
            if (content.Contains('\0')) continue;
            content = SourceRedactor.Redact(content, out var count);
            redacted += count;
            var lines = content.Split('\n');
            var start = 0;
            var fileChars = 0;
            while (start < lines.Length && chars < options.SourceLimit && fileChars < 30000)
            {
                var end = start;
                var length = 0;
                while (end < lines.Length && end - start < 120 && length + lines[end].Length + 1 <= Math.Min(10000, options.BatchLimit)
                    && chars + length + lines[end].Length + 1 <= options.SourceLimit && fileChars + length + lines[end].Length + 1 <= 30000)
                { length += lines[end].Length + 1; end++; }
                if (end == start) break; // Never slice a line and then claim it was fully reviewed.
                chunks.Add(new($"c{chunks.Count + 1}", path, start + 1, end, string.Join('\n', lines[start..end])));
                chars += length;
                fileChars += length;
                start = end;
            }
            if (start < lines.Length) truncated++;
        }
        return new(chunks.ToArray(), candidates.Length, entries.Length - candidates.Length,
            truncated + Math.Max(0, candidates.Length - selected.Length), redacted, chars,
            Convert.ToHexStringLower(SHA256.HashData(data)));
    }

    private static int Priority(string path)
    {
        var lower = path.ToLowerInvariant();
        if (lower.Contains("auth") || lower.Contains("security") || lower.Contains("controller") || lower.Contains("middleware")) return 0;
        if (lower.Contains("service") || lower.Contains("repository") || lower.Contains("model") || lower.EndsWith("program.cs")) return 1;
        if (lower.Contains("test") || lower.Contains("spec") || Manifests.Contains(Path.GetFileName(lower))) return 2;
        return 3;
    }
}

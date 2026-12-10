using System.Text.RegularExpressions;

namespace Anybyte.Servises;

public static class SourceRedactor
{
    private static readonly Regex SensitiveAssignment = new(
        "(?i)(password|passwd|pwd|secret|token|api[_-]?key|connectionstrings?|connectionstring|authorization|private[_-]?key|client[_-]?secret)\\s*[\\\"']?\\s*[:=]",
        RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(150));
    private static readonly Regex KnownCredential = new(
        @"(?i)(?:gh[pousr]_[a-z0-9_]{10,}|github_pat_[a-z0-9_]{10,}|sk-[a-z0-9_-]{12,}|AKIA[A-Z0-9]{16}|eyJ[a-z0-9_-]+\.[a-z0-9_-]+\.[a-z0-9_-]+|(?:postgres(?:ql)?|mongodb(?:\+srv)?|mysql|redis|https?)://[^\s/]+:[^\s@]+@|Bearer\s+[a-z0-9_.-]{12,})",
        RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(150));

    // Replace entire lines; preserve newline count so evidence still maps to repository lines.
    public static string Redact(string text, out int redactedLines)
    {
        var lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        redactedLines = 0;
        var privateKey = false;
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var beginsKey = line.Contains("-----BEGIN ") && line.Contains("PRIVATE KEY-----");
            var endsKey = line.Contains("-----END ") && line.Contains("PRIVATE KEY-----");
            bool redact;
            try { redact = privateKey || beginsKey || SensitiveAssignment.IsMatch(line) || KnownCredential.IsMatch(line); }
            catch (RegexMatchTimeoutException) { redact = true; }
            if (redact) { lines[i] = "[REDACTED: possible credential]"; redactedLines++; }
            if (beginsKey) privateKey = true;
            if (endsKey) privateKey = false;
        }
        return string.Join('\n', lines);
    }
}

namespace Anybyte.Contracts;

public sealed record CodeFinding(string Severity, string Category, string Title, string Path,
    int StartLine, int EndLine, string Evidence, string Explanation, string Impact,
    string Recommendation, string Confidence, string Effort);

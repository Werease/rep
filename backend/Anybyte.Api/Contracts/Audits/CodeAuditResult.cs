namespace Anybyte.Contracts;

public sealed record CodeAuditResult(string Status, string Provider, string Model,
    CodeFinding[] Findings, string[] Summaries, string[] Recommendations, string[] Assumptions,
    string[] Errors, int CompletedBatches, int TotalBatches, int ReviewedFiles, int ReviewedCharacters,
    int EligibleFiles, int ExcludedFiles, int TruncatedFiles, int RedactedLines,
    string[] ReviewedPaths, string[] ReviewedRanges, string SnapshotSha256, int RejectedFindings, int ReasoningCharacters = 0);

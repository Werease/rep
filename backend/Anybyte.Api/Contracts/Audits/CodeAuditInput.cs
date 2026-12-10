namespace Anybyte.Contracts;

public sealed record CodeAuditInput(CodeChunk[] Chunks, int EligibleFiles, int ExcludedFiles,
    int TruncatedFiles, int RedactedLines, int SourceCharacters, string SnapshotSha256);

namespace Anybyte.Contracts;

public sealed record CodeChunk(string Id, string Path, int StartLine, int EndLine, string Content);

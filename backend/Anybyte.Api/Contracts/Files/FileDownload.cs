namespace Anybyte.Contracts;
public record FileDownload(
    string Path,
    string ContentType,
    string? DownloadName = null);

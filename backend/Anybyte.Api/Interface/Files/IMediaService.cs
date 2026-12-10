using Anybyte.Contracts;
namespace Anybyte.Interface;
public interface IMediaService
{
    Task<MediaUploadResponse> UploadAsync(IFormFile file, CancellationToken cancellationToken);
    Task<FileDownload> DownloadAsync(Guid id);
}

using Anybyte.Contracts;
namespace Anybyte.Interface;
public interface IProjectSourcesService
{
    Task<ProjectResponse> ConnectRepositoryAsync(
        Guid id,
        RepoRequest request,
        CancellationToken cancellationToken);
    Task<ProjectResponse> ConnectDemoAsync(Guid id);
    Task<ProjectResponse> UploadArchiveAsync(
        Guid id,
        IFormFile file,
        CancellationToken cancellationToken);
    Task<FileDownload> DownloadArchiveAsync(Guid id);
}

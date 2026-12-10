using Anybyte.Contracts;
using Anybyte.Interface;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace Anybyte.Controllers;
[ApiController]
[Route("api/projects/{id:guid}")]
public sealed class ProjectSourcesController(IProjectSourcesService service) : ControllerBase
{
    [HttpPost("repository")]
    [Authorize]
    public async Task<IActionResult> ConnectRepository(
        [FromRoute] Guid id,
        [FromBody] RepoRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await service.ConnectRepositoryAsync(id, request, cancellationToken));
    }

    [HttpPost("demo-source")]
    [Authorize]
    public async Task<IActionResult> ConnectDemo([FromRoute] Guid id)
    {
        return Ok(await service.ConnectDemoAsync(id));
    }

    [HttpPost("archive")]
    [Authorize]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadArchive(
        [FromRoute] Guid id,
        [FromForm] IFormFile file,
        CancellationToken cancellationToken)
    {
        return Ok(await service.UploadArchiveAsync(id, file, cancellationToken));
    }

    [HttpGet("archive")]
    [Authorize]
    public async Task<IActionResult> DownloadArchive([FromRoute] Guid id)
    {
        var response = await service.DownloadArchiveAsync(id);
        return response.DownloadName == null ? PhysicalFile(response.Path, response.ContentType) : PhysicalFile(response.Path, response.ContentType, response.DownloadName);
    }
}

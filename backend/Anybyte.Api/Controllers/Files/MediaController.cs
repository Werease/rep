using Anybyte.Interface;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace Anybyte.Controllers;
[ApiController]
[Route("api/media")]
public sealed class MediaController(IMediaService service) : ControllerBase
{
    [HttpPost]
    [Authorize]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Upload([FromForm] IFormFile file, CancellationToken cancellationToken)
    {
        return Ok(await service.UploadAsync(file, cancellationToken));
    }

    [HttpGet("/media/{id:guid}")]
    public async Task<IActionResult> Download([FromRoute] Guid id)
    {
        var response = await service.DownloadAsync(id);
        return response.DownloadName == null ? PhysicalFile(response.Path, response.ContentType) : PhysicalFile(response.Path, response.ContentType, response.DownloadName);
    }
}

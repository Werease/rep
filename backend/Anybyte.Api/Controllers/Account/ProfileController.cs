using Anybyte.Contracts;
using Anybyte.Interface;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace Anybyte.Controllers;
[ApiController]
[Route("api/profile")]
public sealed class ProfileController(IProfileService service) : ControllerBase
{
    [HttpPost("avatar")]
    [Authorize]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> SetAvatar([FromForm] IFormFile file, CancellationToken ct)
        => Ok(await service.SetAvatarAsync(file, ct));

    [HttpDelete("avatar")]
    [Authorize]
    public async Task<IActionResult> RemoveAvatar(CancellationToken ct)
        => Ok(await service.RemoveAvatarAsync(ct));

    [HttpPut]
    [Authorize]
    public async Task<IActionResult> Update([FromBody] ProfileRequest request)
    {
        return Ok(await service.UpdateAsync(request));
    }
}

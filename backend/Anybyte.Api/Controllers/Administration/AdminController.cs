using Anybyte.Contracts;
using Anybyte.Interface;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace Anybyte.Controllers;
[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Owner,Admin,Moderator")]
public sealed class AdminController(IAdminService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get()
    {
        return Ok(await service.GetAsync());
    }

    [HttpPost("projects/{id:guid}")]
    public async Task<IActionResult> ReviewProject([FromRoute] Guid id, [FromBody] ReviewRequest request)
    {
        await service.ReviewProjectAsync(id, request);
        return Ok();
    }

    [HttpPost("users/{id:guid}")]
    [Authorize(Roles = "Owner,Admin")]
    public async Task<IActionResult> SetUserBlock([FromRoute] Guid id, [FromBody] UserBlockRequest request)
    {
        await service.SetUserBlockAsync(id, request);
        return Ok();
    }

    [HttpPost("reports/{id:guid}")]
    public async Task<IActionResult> ResolveReport([FromRoute] Guid id, [FromBody] ReasonRequest request)
    {
        await service.ResolveReportAsync(id, request);
        return Ok();
    }

    [HttpPut("users/{id:guid}/role")]
    [Authorize(Roles = "Owner,Admin")]
    public async Task<IActionResult> ChangeUserRole([FromRoute] Guid id, [FromBody] UserRoleRequest request)
    {
        await service.ChangeUserRoleAsync(id, request);
        return NoContent();
    }

    [HttpPost("support/{id:guid}/close")]
    public async Task<IActionResult> CloseSupport([FromRoute] Guid id)
    {
        await service.CloseSupportAsync(id);
        return Ok();
    }

    [HttpPut("users/{id:guid}/platform-role")]
    [Authorize(Roles = "Owner")]
    public async Task<IActionResult> ChangePlatformRole([FromRoute] Guid id, [FromBody] PlatformRoleRequest request)
    {
        await service.ChangePlatformRoleAsync(id, request);
        return NoContent();
    }
}

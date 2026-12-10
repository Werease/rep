using Anybyte.Interface;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace Anybyte.Controllers;
[ApiController]
[Route("api")]
public sealed class DashboardController(IDashboardService service) : ControllerBase
{
    [HttpGet("dashboard")]
    [Authorize]
    public async Task<IActionResult> Get()
    {
        return Ok(await service.GetAsync());
    }

    [HttpGet("activity")]
    [Authorize]
    public async Task<IActionResult> GetActivity()
    {
        return Ok(await service.GetActivityAsync());
    }

    [HttpPost("notifications/read")]
    [Authorize]
    public async Task<IActionResult> ReadNotifications()
    {
        await service.ReadNotificationsAsync();
        return Ok();
    }
}

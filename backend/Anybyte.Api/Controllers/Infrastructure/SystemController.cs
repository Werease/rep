using Anybyte.Interface;
using Microsoft.AspNetCore.Mvc;

namespace Anybyte.Controllers;
[ApiController]
[Route("api")]
public sealed class SystemController(ISessionService service) : ControllerBase
{
    [HttpGet("health")]
    public IActionResult Health([FromServices] IConfiguration config) => Ok(new { status = "ok", demo = config.GetValue<bool>("Demo:Enabled") });
    [HttpGet("session")]
    public async Task<IActionResult> Get()
    {
        return Ok(await service.GetAsync());
    }
}

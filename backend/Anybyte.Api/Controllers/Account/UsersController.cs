using Anybyte.Interface;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace Anybyte.Controllers;
[ApiController]
[Route("api/users")]
public sealed class UsersController(IUsersService service) : ControllerBase
{
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get([FromRoute] Guid id)
    {
        var response = await service.GetAsync(id);
        return response == null ? NotFound() : Ok(response);
    }

    [HttpPost("{id:guid}/block")]
    [Authorize]
    public async Task<IActionResult> ToggleBlock([FromRoute] Guid id)
    {
        return Ok(await service.ToggleBlockAsync(id));
    }
}

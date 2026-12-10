using Anybyte.Interface;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace Anybyte.Controllers;
[ApiController]
[Route("api")]
public sealed class FavoritesController(IFavoritesService service) : ControllerBase
{
    [HttpGet("favorites")]
    [Authorize]
    public async Task<IActionResult> Get()
    {
        return Ok(await service.GetAsync());
    }

    [HttpPost("projects/{id:guid}/favorite")]
    [Authorize]
    public async Task<IActionResult> Toggle([FromRoute] Guid id)
    {
        return Ok(await service.ToggleAsync(id));
    }
}

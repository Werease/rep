using Anybyte.Contracts;
using Anybyte.Interface;
using Microsoft.AspNetCore.Mvc;

namespace Anybyte.Controllers;
[ApiController]
[Route("api/projects")]
public sealed class CatalogController(ICatalogService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] CatalogQuery filters)
    {
        return Ok(await service.SearchAsync(filters));
    }
}

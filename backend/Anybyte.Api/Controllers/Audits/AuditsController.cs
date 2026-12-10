using Anybyte.Contracts;
using Anybyte.Interface;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace Anybyte.Controllers;
[ApiController]
[Route("api")]
public sealed class AuditsController(IAuditsService service) : ControllerBase
{
    [HttpPost("projects/{id:guid}/audits")]
    [Authorize]
    public async Task<IActionResult> Queue([FromRoute] Guid id, [FromBody] AuditRequest request)
    {
        var response = await service.QueueAsync(id, request);
        return Accepted($"/api/audits/{response.Id}", response);
    }

    [HttpGet("audits/{id:guid}")]
    [Authorize]
    public async Task<IActionResult> Get([FromRoute] Guid id)
    {
        return Ok(await service.GetAsync(id));
    }
}

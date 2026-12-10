using Anybyte.Contracts;
using Anybyte.Interface;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace Anybyte.Controllers;
[ApiController]
[Route("api/projects")]
public sealed class ProjectsController(IProjectsService service) : ControllerBase
{
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get([FromRoute] Guid id)
    {
        return Ok(await service.GetAsync(id));
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Create([FromBody] ListingRequest request)
    {
        return Ok(await service.CreateAsync(request));
    }

    [HttpPut("{id:guid}")]
    [Authorize]
    public async Task<IActionResult> Update([FromRoute] Guid id, [FromBody] ListingRequest request)
    {
        return Ok(await service.UpdateAsync(id, request));
    }

    [HttpPost("{id:guid}/submit")]
    [Authorize]
    public async Task<IActionResult> Submit([FromRoute] Guid id)
    {
        await service.SubmitAsync(id);
        return Ok();
    }

    [HttpPost("{id:guid}/state/{operation}")]
    [Authorize]
    public async Task<IActionResult> ChangeState([FromRoute] Guid id, [FromRoute(Name = "operation")] string action)
    {
        return Ok(await service.ChangeStateAsync(id, action));
    }
}

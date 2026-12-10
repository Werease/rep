using Anybyte.Contracts;
using Anybyte.Interface;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace Anybyte.Controllers;
[ApiController]
[Route("api/conversations")]
public sealed class ConversationsController(IConversationsService service) : ControllerBase
{
    [HttpGet]
    [Authorize]
    public async Task<IActionResult> GetAll()
    {
        return Ok(await service.GetAllAsync());
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Create([FromBody] ConversationRequest request)
    {
        return Ok(await service.CreateAsync(request));
    }

    [HttpGet("{id:guid}")]
    [Authorize]
    public async Task<IActionResult> Get([FromRoute] Guid id)
    {
        return Ok(await service.GetAsync(id));
    }
}

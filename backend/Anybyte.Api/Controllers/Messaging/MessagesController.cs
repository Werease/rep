using Anybyte.Contracts;
using Anybyte.Interface;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace Anybyte.Controllers;
[ApiController]
[Route("api")]
public sealed class MessagesController(IMessagesService service) : ControllerBase
{
    [HttpGet("conversations/{id:guid}/messages")]
    [Authorize]
    public async Task<IActionResult> GetHistory([FromRoute] Guid id)
    {
        return Ok(await service.GetHistoryAsync(id));
    }

    [HttpPost("conversations/{id:guid}/messages")]
    [Authorize]
    public async Task<IActionResult> Send([FromRoute] Guid id, [FromBody] TextRequest request)
    {
        return Ok(await service.SendAsync(id, request));
    }

    [HttpPost("messages/{id:guid}/accept")]
    [Authorize]
    public async Task<IActionResult> AcceptOffer([FromRoute] Guid id)
    {
        await service.AcceptOfferAsync(id);
        return Ok();
    }
}

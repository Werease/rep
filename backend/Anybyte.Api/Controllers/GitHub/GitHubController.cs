using Anybyte.Exceptions;
using Anybyte.Interface;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;

namespace Anybyte.Controllers;
[ApiController]
[Route("api/github")]
public sealed class GitHubController(IGitHubService service) : ControllerBase
{
    [HttpGet("start")]
    [EnableRateLimiting("auth")]
    public IActionResult StartAuthorization()
    {
        try { return Redirect(service.GetAuthorizationUrl()); }
        catch (ApiException ex) { return Redirect(service.GetFailureUrl(ex.Message)); }
    }

    [HttpGet("callback")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> CompleteAuthorization(CancellationToken ct)
    {
        try { return Redirect(await service.CompleteAuthorizationAsync(ct)); }
        catch (ApiException ex) { return Redirect(service.GetFailureUrl(ex.Message)); }
    }

    [HttpGet("repositories")]
    [Authorize]
    public async Task<IActionResult> GetRepositories(CancellationToken ct)
    {
        return Ok(await service.GetRepositoriesAsync(ct));
    }

    [HttpGet("connection")]
    [Authorize]
    public async Task<IActionResult> GetConnection() => Ok(await service.GetConnectionAsync());

    [HttpDelete("connection")]
    [Authorize]
    public async Task<IActionResult> Disconnect()
    {
        await service.DisconnectAsync();
        return NoContent();
    }

    [HttpPost("demo-link")]
    [Authorize]
    public async Task<IActionResult> LinkDemo()
    {
        await service.LinkDemoAsync();
        return Ok();
    }
}

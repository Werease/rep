using Anybyte.Contracts;
using Anybyte.Interface;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Anybyte.Controllers;
[ApiController]
[Route("api/auth")]
public sealed class AuthController(IAuthService service) : ControllerBase
{
    [HttpPost("register")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        return Ok(await service.RegisterAsync(request));
    }

    [HttpPost("login")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        return Ok(await service.LoginAsync(request));
    }

    [HttpPost("demo/{persona}")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> LoginDemo([FromRoute] string persona)
    {
        return Ok(await service.LoginDemoAsync(persona));
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await service.LogoutAsync();
        return Ok();
    }
}

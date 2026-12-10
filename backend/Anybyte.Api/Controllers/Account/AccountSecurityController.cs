using Anybyte.Contracts;
using Anybyte.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Anybyte.Controllers;

[ApiController, Route("api/security"), EnableRateLimiting("auth")]
public sealed class AccountSecurityController(IAccountSecurityService service) : ControllerBase
{
    [HttpPost("recovery/start")]
    public async Task<IActionResult> StartRecovery(PasswordRecoveryRequest request)
    {
        await service.RequestRecoveryAsync(request);
        return NoContent();
    }

    [HttpPost("recovery/verify")]
    public async Task<IActionResult> VerifyRecovery(EmailCodeRequest request)
    {
        await service.VerifyRecoveryAsync(request);
        return NoContent();
    }

    [HttpPost("recovery/password")]
    public async Task<IActionResult> CompleteRecovery(RecoveredPasswordRequest request)
    {
        await service.CompleteRecoveryAsync(request);
        return NoContent();
    }

    [HttpGet("pending")] public async Task<IActionResult> Pending() => Ok(await service.PendingAsync());
    [HttpPost("confirm")] public async Task<IActionResult> Confirm(EmailCodeRequest request) => Ok(await service.ConfirmAsync(request));
    [HttpPost("resend")] public async Task<IActionResult> Resend() => Ok(await service.ResendAsync());
    [HttpPost("enrol-email")] public async Task<IActionResult> Enrol(ChangeEmailRequest request) => Ok(await service.EnrolEmailAsync(request));
    [Authorize, HttpPost("password")] public async Task<IActionResult> Password(ChangePasswordRequest request) => Ok(await service.ChangePasswordAsync(request));
    [Authorize, HttpPost("email")] public async Task<IActionResult> Email(ChangeEmailRequest request) => Ok(await service.ChangeEmailAsync(request));
}

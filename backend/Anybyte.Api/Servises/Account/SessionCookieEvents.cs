using Anybyte.Data;
using Anybyte.Extensions;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Anybyte.Configuration;
using Microsoft.Extensions.Options;

namespace Anybyte.Servises;
public sealed class SessionCookieEvents(AppDb db, IOptions<EmailOptions> options) : CookieAuthenticationEvents
{
    public override Task RedirectToLogin(RedirectContext<CookieAuthenticationOptions> context)
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    }

    public override Task RedirectToAccessDenied(RedirectContext<CookieAuthenticationOptions> context)
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    }

    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var user = await db.Users.FindAsync(context.Principal!.Id());
        if (user == null || user.RegistrationPending || !user.Blocked && context.Principal!.FindFirstValue(ClaimTypes.Role) != user.Role)
        {
            context.RejectPrincipal();
            return;
        }
        var security = await db.AccountSecurity.FindAsync(user.Id);
        var fingerprint = context.Principal!.FindFirstValue("credentials");
        if (fingerprint == null ? security != null : fingerprint != CredentialFingerprint.For(user, security?.Version))
        {
            context.RejectPrincipal();
            return;
        }
        if (options.Value.Enabled && context.Principal!.FindFirstValue("email-factor") != "yes"
            && (options.Value.RequireGitHubCode || context.Principal!.FindFirstValue("login-method") != "github"))
            context.RejectPrincipal();
    }
}

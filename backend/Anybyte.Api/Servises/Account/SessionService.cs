using Anybyte.Contracts;
using Anybyte.Data;
using Anybyte.Extensions;
using Anybyte.Interface;
using Anybyte.Mappings;
using Anybyte.Models;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;
using Anybyte.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Servises;
public sealed class SessionService(
    AppDb db,
    IAccessService access,
    IUserBanService bans,
    IConfiguration configuration,
    IOptions<GitHubOptions> githubOptions,
    IOptions<EmailOptions> emailOptions,
    IAntiforgery antiforgery,
    IHttpContextAccessor accessor) : ISessionService
{
    private HttpContext Context => accessor.HttpContext ?? throw new InvalidOperationException("HTTP request is unavailable");

    public async Task<SessionResponse> GetAsync()
    {
        // Remove cookies from the retired optional catalog-preferences feature.
        foreach (var name in new[] { "anybyte.consent", "anybyte.catalog-sort" })
            if (Context.Request.Cookies.ContainsKey(name))
                Context.Response.Cookies.Delete(name, new CookieOptions { Path = "/", HttpOnly = true, SameSite = SameSiteMode.Lax });
        var user = await db.Users.FindAsync(access.UserId);
        var ai = configuration.GetSection("AI").Get<AiAuditOptions>() ?? new();
        Context.Response.Headers.CacheControl = "no-store";
        return new SessionResponse(user == null ? null : UserMapper.ToResponse(user, await bans.GetAsync(user)), antiforgery.GetAndStoreTokens(Context).RequestToken, configuration.GetValue<bool>("Demo:Enabled"), githubOptions.Value.IsConfigured, ai.IsConfigured, emailOptions.Value.Enabled);
    }

    public async Task SignInAsync(User user, bool emailFactor = false, string method = "password")
    {
        var version = await db.AccountSecurity.AsNoTracking().Where(x => x.UserId == user.Id).Select(x => (Guid?)x.Version).SingleOrDefaultAsync();
        emailFactor |= Context.User.Id() == user.Id && Context.User.FindFirstValue("email-factor") == "yes";
        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Name, user.Name), new Claim(ClaimTypes.Role, user.Role),
            new Claim("credentials", CredentialFingerprint.For(user, version)), new Claim("email-factor", emailFactor ? "yes" : "no"), new Claim("login-method", method) }, CookieAuthenticationDefaults.AuthenticationScheme);
        await Context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity), new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7) });
    }

    public Task SignOutAsync() => Context.SignOutAsync();
}

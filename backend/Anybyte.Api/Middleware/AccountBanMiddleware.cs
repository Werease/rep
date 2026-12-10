using Anybyte.Data;
using Anybyte.Extensions;
using Anybyte.Interface;
namespace Anybyte.Middleware;

public sealed class AccountBanMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, AppDb db, IUserBanService bans)
    {
        var path = context.Request.Path;
        if (context.User.Identity?.IsAuthenticated == true &&
            (path.StartsWithSegments("/api") || path.StartsWithSegments("/hubs")))
        {
            var user = await db.Users.FindAsync(context.User.Id());
            if (user?.Blocked == true && !Allowed(path, context.Request.Method))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.Headers.CacheControl = "no-store";
                await context.Response.WriteAsJsonAsync(new { error = "Аккаунт заблокирован", code = "account_banned", ban = await bans.GetAsync(user) });
                return;
            }
        }
        await next(context);
    }

    private static bool Allowed(PathString path, string method) =>
        method == "GET" && (path == "/api/session" || path == "/api/github/start" || path == "/api/github/callback") ||
        method == "POST" && (path == "/api/auth/login" || path == "/api/auth/logout");
}

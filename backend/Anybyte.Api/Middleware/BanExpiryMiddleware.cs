using Anybyte.Interface;
namespace Anybyte.Middleware;

public sealed class BanExpiryMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IUserBanService bans)
    {
        if (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/hubs"))
            await bans.ExpireDueAsync(context.RequestAborted);
        await next(context);
    }
}

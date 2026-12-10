using Microsoft.AspNetCore.Antiforgery;

namespace Anybyte.Middleware;
public sealed class CsrfMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IAntiforgery antiforgery)
    {
        if (context.Request.Path.StartsWithSegments("/api") && context.Request.Method is not ("GET" or "HEAD" or "OPTIONS"))
        {
            await antiforgery.ValidateRequestAsync(context);
        }

        await next(context);
    }
}

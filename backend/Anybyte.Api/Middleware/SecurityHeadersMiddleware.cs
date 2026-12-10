using Anybyte.Exceptions;
namespace Anybyte.Middleware;
public sealed class SecurityHeadersMiddleware(RequestDelegate next, IConfiguration configuration)
{
    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        context.Response.Headers["X-Frame-Options"] = "DENY";
        context.Response.Headers["Content-Security-Policy"] = "default-src 'self'; img-src 'self' data:; style-src 'self' 'unsafe-inline' https://fonts.googleapis.com; " + "script-src 'self'; connect-src 'self' ws://127.0.0.1:5173 ws://127.0.0.1:5080; " + "font-src 'self' https://fonts.gstatic.com; frame-ancestors 'none'; base-uri 'self'; form-action 'self'";
        if (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/hubs"))
        {
            context.Response.Headers.CacheControl = "no-cache, no-store";
            var origin = context.Request.Headers.Origin.ToString();
            var ownOrigin = $"{context.Request.Scheme}://{context.Request.Host}";
            if (origin != "" && origin != configuration["App:Origin"] && origin != ownOrigin)
                throw new ApiException(403, "Недопустимый источник запроса");
        }

        await next(context);
    }
}

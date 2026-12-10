using Anybyte.Exceptions;
using Microsoft.AspNetCore.Antiforgery;

namespace Anybyte.Middleware;
public sealed class ApiExceptionMiddleware(RequestDelegate next, ILogger<ApiExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // The browser disconnected or explicitly aborted its request. There is no client to send JSON to.
            if (!context.Response.HasStarted)
                context.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;
        }
        catch (ApiException exception)
        {
            await WriteErrorAsync(context, exception.Status, exception.Message);
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException)
        {
            await WriteErrorAsync(context, 409, "Данные изменились. Обновите страницу и повторите действие.");
        }
        catch (AntiforgeryValidationException)
        {
            await WriteErrorAsync(context, 400, "Сессия формы устарела. Обновите страницу.");
        }
        catch (BadHttpRequestException)
        {
            await WriteErrorAsync(context, 400, "Некорректный запрос или превышен размер файла");
        }
        catch (Exception exception)
        {
            // Never log exception messages/SQL/provider response bodies: they may contain credentials.
            logger.LogError("Request failed: {Type}; TraceId={TraceId}; Method={Method}; Endpoint={Endpoint}; Frames={Frames}",
                exception.GetType().Name, context.TraceIdentifier, context.Request.Method,
                context.GetEndpoint()?.DisplayName,
                string.Join(" <- ", (new System.Diagnostics.StackTrace(exception, false).GetFrames() ?? [])
                    .Select(x => x.GetMethod()).Where(x => x?.DeclaringType?.Namespace?.StartsWith("Anybyte") == true)
                    .Take(8).Select(x => x!.DeclaringType!.Name + "." + x.Name)));
            await WriteErrorAsync(context, 500, "Не удалось выполнить запрос. Повторите попытку.");
        }
    }

    private static async Task WriteErrorAsync(
        HttpContext context,
        int status,
        string message)
    {
        if (context.Response.HasStarted || context.RequestAborted.IsCancellationRequested)
            return;
        context.Response.StatusCode = status;
        context.Response.Headers["X-Request-Id"] = context.TraceIdentifier;
        try
        {
            await context.Response.WriteAsJsonAsync(new { error = message }, context.RequestAborted);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // The client may disconnect while the error response is being written.
        }
    }
}

using Anybyte.Exceptions;
using Anybyte.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Anybyte.GitHub.Tests;

public static class RequestCancellationChecks
{
    public static async Task RunAsync(Action<bool, string> check)
    {
        foreach (var exception in new OperationCanceledException[] { new TaskCanceledException(), new OperationCanceledException() })
        {
            using var canceled = new CancellationTokenSource();
            canceled.Cancel();
            var context = Context(canceled.Token);
            var logger = new RecordingLogger();
            await new ApiExceptionMiddleware(_ => Task.FromException(exception), logger).InvokeAsync(context);
            check(logger.Errors == 0 && context.Response.StatusCode == 499 && context.Response.Body.Length == 0,
                "Browser cancellation is not logged as a server failure: " + exception.GetType().Name);
        }

        {
            var context = Context();
            var logger = new RecordingLogger();
            await new ApiExceptionMiddleware(_ => Task.FromException(new TaskCanceledException()), logger).InvokeAsync(context);
            check(logger.Errors == 1 && context.Response.StatusCode == 500 && context.Response.Body.Length > 0,
                "Cancellation without an aborted HTTP request remains an observable error");
        }

        {
            using var canceled = new CancellationTokenSource();
            canceled.Cancel();
            var context = Context(canceled.Token);
            var logger = new RecordingLogger();
            await new ApiExceptionMiddleware(_ => Task.FromException(new ApiException(403, "Denied")), logger).InvokeAsync(context);
            check(context.Response.Body.Length == 0,
                "Error handler does not write JSON after the browser disconnected");
        }

        {
            using var canceled = new CancellationTokenSource();
            var context = Context(canceled.Token);
            var logger = new RecordingLogger();
            context.Response.Body = new DisconnectOnWriteStream(canceled);
            await new ApiExceptionMiddleware(_ => Task.FromException(new ApiException(403, "Denied")), logger).InvokeAsync(context);
            check(canceled.IsCancellationRequested && logger.Errors == 0,
                "Disconnect during an error response does not leak another cancellation exception");
        }
    }

    private static DefaultHttpContext Context(CancellationToken ct = default)
    {
        var context = new DefaultHttpContext { RequestAborted = ct };
        context.Response.Body = new MemoryStream();
        return context;
    }

    private sealed class RecordingLogger : ILogger<ApiExceptionMiddleware>
    {
        public int Errors { get; private set; }
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        { if (logLevel >= LogLevel.Error) Errors++; }
    }

    private sealed class DisconnectOnWriteStream(CancellationTokenSource canceled) : MemoryStream
    {
        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            canceled.Cancel();
            return ValueTask.FromCanceled(canceled.Token);
        }
    }
}

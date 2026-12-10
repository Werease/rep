using Anybyte.Interface;
namespace Anybyte.BackgroundServices;
public sealed class AuditWorker(IServiceScopeFactory scopes, ILogger<AuditWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<IAuditProcessingService>().ProcessNextAsync(ct);
            }
            catch (OperationCanceledException)when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogWarning("Audit queue failed: {Type}", exception.GetType().Name);
            }

            await Task.Delay(1500, ct);
        }
    }
}

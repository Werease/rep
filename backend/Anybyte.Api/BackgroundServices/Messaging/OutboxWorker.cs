using Anybyte.Interface;
namespace Anybyte.BackgroundServices;
public sealed class OutboxWorker(IServiceScopeFactory scopes, ILogger<OutboxWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<IOutboxDeliveryService>().DeliverPendingAsync(ct);
            }
            catch (OperationCanceledException)when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogWarning("Outbox delivery failed: {Type}", exception.GetType().Name);
            }

            await Task.Delay(750, ct);
        }
    }
}

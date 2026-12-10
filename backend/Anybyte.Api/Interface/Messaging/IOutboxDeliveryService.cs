namespace Anybyte.Interface;
public interface IOutboxDeliveryService
{
    Task DeliverPendingAsync(CancellationToken ct);
}

namespace Anybyte.Interface;
public interface IAuditProcessingService
{
    Task ProcessNextAsync(CancellationToken ct);
}

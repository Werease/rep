using Anybyte.Contracts;
namespace Anybyte.Interface;
public interface IAuditsService
{
    Task<AuditQueuedResponse> QueueAsync(Guid id, AuditRequest request);
    Task<AuditResponse> GetAsync(Guid id);
}

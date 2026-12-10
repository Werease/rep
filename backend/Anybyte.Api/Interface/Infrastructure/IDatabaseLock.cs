using Microsoft.EntityFrameworkCore.Storage;

namespace Anybyte.Interface;
public interface IDatabaseLock
{
    Task<IDbContextTransaction> AcquireAsync(string scope, string key, CancellationToken ct = default);
    Task LockAsync(string scope, string key, CancellationToken ct = default);
}

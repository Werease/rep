using Microsoft.EntityFrameworkCore.Storage;

namespace Anybyte.Interface;

public interface IRoleManagementLock
{
    Task<IDbContextTransaction> AcquireAsync();
}

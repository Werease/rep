using Anybyte.Data;
using Anybyte.Interface;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System.Data;

namespace Anybyte.Servises;

// All role/block/bootstrap writes share this database lock. SQLite starts an immediate write transaction;
// PostgreSQL also needs a transaction-scoped advisory lock to serialize owner count checks across instances.
public sealed class RoleManagementLock(AppDb db) : IRoleManagementLock
{
    public async Task<IDbContextTransaction> AcquireAsync()
    {
        var transaction = db.Database.IsNpgsql()
            ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted)
            : await db.Database.BeginTransactionAsync();
        try
        {
            if (db.Database.IsNpgsql())
                await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(415964, 1)");
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }
}

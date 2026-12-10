using Anybyte.Data;
using Anybyte.Interface;
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Anybyte.Servises;
public sealed class DatabaseLock(AppDb db) : IDatabaseLock
{
    public async Task<IDbContextTransaction> AcquireAsync(string scope, string key, CancellationToken ct = default)
    {
        var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            await LockAsync(scope, key, ct);
            return transaction;
        }
        catch { await transaction.DisposeAsync(); throw; }
    }
    public async Task LockAsync(string scope, string key, CancellationToken ct = default)
    {
        if (db.Database.CurrentTransaction == null) throw new InvalidOperationException("Lock requires a transaction.");
        if (db.Database.IsNpgsql())
        {
            var id = BinaryPrimitives.ReadInt64BigEndian(SHA256.HashData(Encoding.UTF8.GetBytes(scope + ":" + key)));
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({id})", ct);
        }
    }
}

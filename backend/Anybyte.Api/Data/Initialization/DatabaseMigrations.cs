using Anybyte.Servises;
using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Anybyte.Data;

public static class DatabaseMigrations
{
    public static async Task ApplyAsync(AppDb db, CancellationToken ct = default)
    {
        var history = db.GetService<IHistoryRepository>();
        var applied = await history.GetAppliedMigrationsAsync(ct);
        if (applied.Count == 0 && await HasLegacyUsersAsync(db, ct))
        {
            // Only the known pre-migrations schema is adopted. Never drop/recreate user tables.
            await BanSchemaUpgrade.ApplyAsync(db);
            await AccountSecuritySchema.ApplyAsync(db);
            var assembly = db.GetService<IMigrationsAssembly>();
            var baseline = assembly.Migrations.OrderBy(x => x.Key).First();
            var migration = assembly.CreateMigration(baseline.Value, db.Database.ProviderName!);
            var model = db.GetService<IModelRuntimeInitializer>().Initialize(migration.TargetModel, designTime: true);
            var connection = db.Database.GetDbConnection();
            await db.Database.OpenConnectionAsync(ct);
            try
            {
                foreach (var table in model.GetRelationalModel().Tables)
                {
                    using var command = connection.CreateCommand();
                    command.CommandText = "SELECT * FROM \"" + table.Name.Replace("\"", "\"\"") + "\" WHERE 1=0";
                    using var reader = await command.ExecuteReaderAsync(CommandBehavior.SchemaOnly, ct);
                    var actual = Enumerable.Range(0, reader.FieldCount).Select(reader.GetName).ToHashSet();
                    if (!actual.SetEquals(table.Columns.Select(x => x.Name)))
                        throw new InvalidOperationException($"Legacy schema mismatch in {table.Name}. Back up and review the schema before adopting migrations.");
                }
            }
            finally { await db.Database.CloseConnectionAsync(); }
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            await db.Database.ExecuteSqlRawAsync(history.GetCreateIfNotExistsScript(), ct);
            await db.Database.ExecuteSqlRawAsync(history.GetInsertScript(new HistoryRow(baseline.Key, "10.0.12")), ct);
            await transaction.CommitAsync(ct);
        }
        await db.Database.MigrateAsync(ct);
        // Batched restartable backfill uses the same normalization as ordinary writes (including Cyrillic).
        while (true)
        {
            var batch = await db.Projects.Where(x => x.SearchText == "" || x.SearchVersion < SearchNormalizer.Version).OrderBy(x => x.Id).Take(250).ToListAsync(ct);
            if (batch.Count == 0) break;
            foreach (var project in batch) db.Entry(project).Property(x => x.StackJson).IsModified = true;
            await db.SaveChangesAsync(ct);
            db.ChangeTracker.Clear();
        }
    }

    private static async Task<bool> HasLegacyUsersAsync(AppDb db, CancellationToken ct)
    {
        // SQLite may create an empty file here; PostgreSQL deployment provisions its database separately.
        await db.Database.OpenConnectionAsync(ct);
        try
        {
            using var command = db.Database.GetDbConnection().CreateCommand();
            command.CommandText = db.Database.IsNpgsql()
                ? "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = current_schema() AND table_name = 'Users'"
                : "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'Users'";
            return Convert.ToInt64(await command.ExecuteScalarAsync(ct)) != 0;
        }
        finally { await db.Database.CloseConnectionAsync(); }
    }
}

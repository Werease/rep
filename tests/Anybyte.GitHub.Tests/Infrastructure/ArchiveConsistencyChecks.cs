using Anybyte.Contracts;
using Anybyte.Data;
using Anybyte.Mappings;
using Anybyte.Models;
using Anybyte.Servises;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using System.IO.Compression;
using System.Security.Claims;

namespace Anybyte.GitHub.Tests;

public static class ArchiveConsistencyChecks
{
    private sealed class FailSave : SaveChangesInterceptor
    {
        public bool Fail { get; set; }
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
            => Fail ? throw new IOException("Simulated database write failure") : ValueTask.FromResult(result);
    }
    public static async Task RunAsync(Action<bool, string> check)
    {
        var root = Path.Combine(Path.GetTempPath(), "anybyte-archive-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        await using var connection = new SqliteConnection("Data Source=:memory:"); await connection.OpenAsync();
        var failure = new FailSave();
        await using var db = new AppDb(new DbContextOptionsBuilder<AppDb>().UseSqlite(connection).AddInterceptors(failure).Options);
        await DatabaseMigrations.ApplyAsync(db);
        var old = Path.Combine(root, Guid.NewGuid() + ".zip");
        using (var archive = ZipFile.Open(old, ZipArchiveMode.Create))
        { using var writer = new StreamWriter(archive.CreateEntry("main.ts").Open()); writer.Write("export const value = 42;"); }
        try
        {
            var user = new User { Email = "archive@example.test", Name = "Archive seller" };
            var project = new Project { SellerId = user.Id, Source = "zip", ArchivePath = old, Title = "Archive project" };
            db.Users.Add(user); db.Projects.Add(project); await db.SaveChangesAsync();
            var http = new HttpContextAccessor { HttpContext = new DefaultHttpContext {
                User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, user.Id.ToString())], "fixture")) } };
            var service = new ProjectSourcesService(db, new AccessService(db, http), new ProjectMapper(), new ProjectAssetService(db), null!,
                new ConfigurationBuilder().Build(), new DatabaseLock(db), root);
            await using var stream = new MemoryStream(await File.ReadAllBytesAsync(old));
            var file = new FormFile(stream, 0, stream.Length, "file", "project.zip");
            failure.Fail = true;
            try { await service.UploadArchiveAsync(project.Id, file, default); check(false, "Database write should fail"); }
            catch (IOException) { }
            failure.Fail = false; db.ChangeTracker.Clear();
            check(File.Exists(old) && (await db.Projects.SingleAsync()).ArchivePath == old && await db.FileDeletions.CountAsync() == 0,
                "A failed ZIP replacement preserves the previous archive and rolls back the deletion queue");
            stream.Position = 0;
            await service.UploadArchiveAsync(project.Id, file, default);
            check(File.Exists(old) && (await db.Projects.SingleAsync()).ArchivePath != old && await db.FileDeletions.CountAsync() == 1,
                "Successful ZIP replacement commits the new reference before scheduling old-file deletion");
            var run = new AuditRun { ProjectId = project.Id, UserId = user.Id };
            db.Audits.Add(run); await db.SaveChangesAsync();
            await new FileCleanupService(db, root).RunAsync(default);
            check(File.Exists(old), "Cleanup retains an archive while its project has an active audit");
            run.Status = "failed"; await db.SaveChangesAsync();
            var orphan = Path.Combine(root, Guid.NewGuid() + ".zip"); await File.WriteAllTextAsync(orphan, "orphan"); File.SetLastWriteTimeUtc(orphan, DateTime.UtcNow.AddDays(-2));
            var unknown = Path.Combine(root, "manual-file.zip"); await File.WriteAllTextAsync(unknown, "manual"); File.SetLastWriteTimeUtc(unknown, DateTime.UtcNow.AddDays(-2));
            await new FileCleanupService(db, root).RunAsync(default);
            check(!File.Exists(old) && !File.Exists(orphan) && File.Exists(unknown) && File.Exists((await db.Projects.SingleAsync()).ArchivePath),
                "Cleanup removes committed old files and aged generated orphans while preserving current and unknown files");
        }
        finally
        {
            // This directory is freshly created by this test and contains no user data.
            foreach (var path in Directory.EnumerateFiles(root)) File.Delete(path);
            Directory.Delete(root);
        }
    }
}

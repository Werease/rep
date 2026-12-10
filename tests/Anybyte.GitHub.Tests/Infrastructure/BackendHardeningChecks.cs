using Anybyte.Configuration;
using Anybyte.Contracts;
using Anybyte.Data;
using Anybyte.Interface;
using Anybyte.Models;
using Anybyte.Serialization;
using Anybyte.Servises;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System.IO.Compression;
using System.Text.Json;

namespace Anybyte.GitHub.Tests;

public static class BackendHardeningChecks
{
    public static async Task PostgreSqlLegacyAsync(AppDb db, Action<bool, string> check)
    {
        var user = new User { Email = "pg-legacy@example.test", Name = "PG legacy fixture" };
        var project = new Project { SellerId = user.Id, Title = "Старый проект", Withdrawn = true, ReviewReason = "Moderation fixture", StackJson = "[\"React\"]" };
        db.Users.Add(user); db.Projects.Add(project); await db.SaveChangesAsync(); db.ChangeTracker.Clear();
        await db.GetService<IMigrator>().MigrateAsync((await db.Database.GetAppliedMigrationsAsync()).First());
        await db.Database.ExecuteSqlRawAsync("DROP TABLE \"__EFMigrationsHistory\"");
        db.Audits.AddRange(new AuditRun { ProjectId = project.Id, UserId = user.Id }, new AuditRun { ProjectId = project.Id, UserId = user.Id });
        await db.SaveChangesAsync(); db.ChangeTracker.Clear();
        await DatabaseMigrations.ApplyAsync(db); await DatabaseMigrations.ApplyAsync(db);
        check((await db.Projects.SingleAsync()).ModerationHidden && await db.ProjectTags.AnyAsync(x => x.Value == "react")
            && await db.Users.CountAsync() == 1, "Live PostgreSQL adopts the legacy schema repeatedly without losing user or project data");
        check(await db.Audits.CountAsync(x => x.Status == "queued") == 1 && await db.Audits.CountAsync(x => x.Status == "failed") == 1,
            "Live PostgreSQL migration resolves old duplicate jobs before creating the unique active-audit index");
        db.ChangeTracker.Clear();
        await db.Audits.ExecuteDeleteAsync(); await db.Projects.ExecuteDeleteAsync(); await db.Users.ExecuteDeleteAsync();
    }

    public static async Task RunAsync(IServiceProvider services, string origin, BanChecks.TestClock clock, FakeEmailSender mail, Action<bool, string> check)
    {
        using var seller = new BrowserClient(origin);
        using var buyer = new BrowserClient(origin);
        using var admin = new BrowserClient(origin);
        await seller.Register("hardening-seller"); await buyer.Register("hardening-buyer");
        var sellerId = (await seller.Session()).GetProperty("user").GetProperty("id").GetGuid();
        var buyerId = (await buyer.Session()).GetProperty("user").GetProperty("id").GetGuid();
        await admin.Session();
        await admin.Json("/api/auth/login", HttpMethod.Post, new { email = "role-admin@example.test", password = AdminRoleChecks.Password });
        await admin.Session();
        var project = new Project { SellerId = sellerId, Title = "Книжная платформа", Tagline = "Библиотека для команды", Description = "Удобный поиск книг по авторам",
            Price = 1234, Review = "approved", Source = "zip", RightsConfirmed = true, StackJson = "[\"React\",\"PostgreSQL\"]", LanguagesJson = "{\"TypeScript\":100}" };
        var second = new Project { SellerId = sellerId, Title = "Книжная платформа два", Description = "Поиск книг", Price = 2234, Review = "approved", Source = "demo" };
        var chat = new Conversation { BuyerId = buyerId, SellerId = sellerId, ProjectId = project.Id, Subject = project.Title };
        var sameTime = DateTime.UtcNow.AddDays(-2);
        var messages = Enumerable.Range(0, 115).Select(i => new Message { ConversationId = chat.Id, SenderId = buyerId, Text = "Message " + i, CreatedAt = sameTime }).ToArray();
        await using (var scope = services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            (await db.Users.FindAsync(sellerId))!.GitHubId = "991122";
            db.Projects.AddRange(project, second); db.Conversations.Add(chat); db.Messages.AddRange(messages);
            await db.SaveChangesAsync();
        }
        var url = "/api/projects/" + project.Id;
        var catalog = await buyer.Json("/api/projects?q=" + Uri.EscapeDataString("КНИЖНАЯ авторАм") + "&stack=react&language=typescript&min=1000&max=2000&size=1");
        check(catalog.GetProperty("total").GetInt32() == 1 && catalog.GetProperty("items")[0].GetProperty("id").GetGuid() == project.Id,
            "Catalog combines case-insensitive multiword Cyrillic search with indexed tags and price filters");
        var p1 = await buyer.Json($"/api/projects?seller={sellerId}&sort=price-asc&size=1&page=1");
        var p2 = await buyer.Json($"/api/projects?seller={sellerId}&sort=price-asc&size=1&page=2");
        check(p1.GetProperty("items")[0].GetProperty("id").GetGuid() != p2.GetProperty("items")[0].GetProperty("id").GetGuid(), "Catalog pages have stable ordering without duplicate rows");
        foreach (var invalid in new[] { "page=0", "size=999", "min=2&max=1", "sort=invalid", "seller=invalid" }) await buyer.Json("/api/projects?" + invalid, expected: 400);
        check(true, "Invalid catalog parameters are rejected instead of silently returning unrelated results");
        await Task.WhenAll(buyer.Json(url), buyer.Json(url));
        await buyer.Json(url);
        await using (var scope = services.CreateAsyncScope())
            check((await scope.ServiceProvider.GetRequiredService<AppDb>().Projects.FindAsync(project.Id))!.Views == 1, "Concurrent repeated views from one account count once");

        await admin.Json("/api/admin/projects/" + project.Id, HttpMethod.Post, new { action = "hide", reason = "Fixture moderation restriction" });
        await seller.Json(url + "/state/resume", HttpMethod.Post, new { }, 409);
        await buyer.Json(url, expected: 404);
        await seller.Json(url + "/submit", HttpMethod.Post, new { });
        await buyer.Json(url, expected: 404);
        check(true, "Seller resume and resubmission cannot bypass a moderation restriction");
        var pending = await seller.Json(url);
        await admin.Json("/api/admin/projects/" + project.Id, HttpMethod.Post, new { action = "approve", expectedUpdatedAt = pending.GetProperty("updatedAt").GetDateTime() });
        await buyer.Json(url);
        check(true, "Explicit moderator approval restores the restricted listing");

        var history = await seller.Json($"/api/conversations/{chat.Id}/messages?size=20");
        var allIds = history.EnumerateArray().Select(x => x.GetProperty("id").GetGuid()).ToHashSet();
        var cursor = history[0].GetProperty("id").GetGuid();
        while (true)
        {
            history = await seller.Json($"/api/conversations/{chat.Id}/messages?size=20&before={cursor}");
            if (history.GetArrayLength() == 0) break;
            foreach (var item in history.EnumerateArray())
                if (!allIds.Add(item.GetProperty("id").GetGuid())) throw new Exception("Message cursor repeated a row at a shared timestamp");
            cursor = history[0].GetProperty("id").GetGuid();
        }
        check(allIds.Count == 115, "Cursor traverses the complete chat history without skipping equal timestamps");
        await seller.Json($"/api/conversations/{chat.Id}/messages?before={Guid.NewGuid()}", expected: 400);
        await seller.Json("/api/conversations?size=101", expected: 400);
        var chats = await seller.Json("/api/conversations?q=" + Uri.EscapeDataString("hardening-buyer"));
        check(chats.EnumerateArray().Any(x => x.GetProperty("id").GetGuid() == chat.Id), "Chat search includes the other participant before pagination");
        var overview = await admin.Json("/api/admin?users-size=1&projects-review=pending&logs-size=1");
        check(overview.GetProperty("users").GetArrayLength() == 1 && overview.GetProperty("stats").GetProperty("users").GetInt32() > 1,
            "Admin list is bounded while aggregate counts cover all users");
        await admin.Json("/api/admin?users-page=0", expected: 400);
        var dashboard = await seller.Json("/api/dashboard?projects-size=1");
        check(dashboard.GetProperty("projects").GetArrayLength() == 1 && dashboard.GetProperty("stats").GetProperty("projects").GetInt32() == 2,
            "Dashboard pagination preserves totals for all projects");

        var offer = await buyer.Json($"/api/conversations/{chat.Id}/messages", HttpMethod.Post, new { text = "My offer", offer = 1200 });
        var offerId = offer.GetProperty("id").GetGuid();
        var accepted = await Task.WhenAll(seller.Status($"/api/messages/{offerId}/accept", HttpMethod.Post, new { }), seller.Status($"/api/messages/{offerId}/accept", HttpMethod.Post, new { }));
        check(accepted.Count(x => x == 200) == 1 && accepted.Count(x => x == 409) == 1, "Concurrent acceptance commits one agreement and rejects the duplicate");
        await using (var scope = services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            check(await db.Messages.CountAsync(x => x.ConversationId == chat.Id && x.Text.Contains("согласована")) == 1, "Accepting an offer creates exactly one agreement message");
            var closedOffer = new Message { ConversationId = chat.Id, SenderId = buyerId, Text = "Closed offer", Offer = 100 };
            db.Messages.Add(closedOffer); (await db.Conversations.FindAsync(chat.Id))!.Status = "closed"; await db.SaveChangesAsync();
            await seller.Json($"/api/messages/{closedOffer.Id}/accept", HttpMethod.Post, new { }, 403);
        }
        check(true, "An offer cannot be accepted in a closed chat");
        var queue = await Task.WhenAll(seller.Status(url + "/audits", HttpMethod.Post, new { }), seller.Status(url + "/audits", HttpMethod.Post, new { }));
        check(queue.Count(x => x == 202) == 1 && queue.Count(x => x == 409) == 1, "Concurrent audit requests create exactly one active job");
        await using (var scope = services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            await db.Audits.Where(x => x.UserId == sellerId).ExecuteDeleteAsync();
            db.Audits.AddRange(Enumerable.Range(0, 10).Select(_ => new AuditRun { ProjectId = project.Id, UserId = sellerId, Status = "completed" }));
            await db.SaveChangesAsync();
        }
        await seller.Json(url + "/audits", HttpMethod.Post, new { }, 429);
        check(true, "Audit quota remains enforced after duplicate request protection");
        await RegistrationRecoveryAsync(services, origin, clock, mail, check);
        await PersistenceAsync(check);
    }

    private static async Task RegistrationRecoveryAsync(IServiceProvider services, string origin, BanChecks.TestClock clock, FakeEmailSender mail, Action<bool, string> check)
    {
        var settings = services.GetRequiredService<IOptions<EmailOptions>>().Value;
        settings.Enabled = true; settings.Username = "noreply@any-byte.ru"; settings.Password = "fixture-only";
        const string email = "registration-retry@example.test";
        using var failed = new BrowserClient(origin); using var retry = new BrowserClient(origin);
        try
        {
            clock.Now = DateTimeOffset.UtcNow.AddMinutes(10); mail.Fail = true;
            await failed.Session();
            await failed.Json("/api/auth/register", HttpMethod.Post, new { name = "Failed delivery", email, password = "FirstPassword2026!" }, 503);
            mail.Fail = false; clock.Now = clock.Now.Value.AddMinutes(2);
            await retry.Session();
            await retry.Json("/api/auth/register", HttpMethod.Post, new { name = "Verified owner", email, password = "SecondPassword2026!" });
            await using (var scope = services.CreateAsyncScope())
            {
                var user = await scope.ServiceProvider.GetRequiredService<AppDb>().Users.SingleAsync(x => x.Email == email);
                check(user.RegistrationPending && user.Name == "Failed delivery" && new PasswordHasher<User>().VerifyHashedPassword(user, user.PasswordHash, "FirstPassword2026!") != PasswordVerificationResult.Failed,
                    "Retrying registration after SMTP failure cannot replace credentials before email verification");
            }
            await retry.Json("/api/security/confirm", HttpMethod.Post, new { code = mail.Last.Code });
            check((await retry.Session()).GetProperty("user").GetProperty("name").GetString() == "Verified owner", "Mail owner can finish a previously failed registration with their own credentials");
            await failed.Json("/api/auth/login", HttpMethod.Post, new { email, password = "FirstPassword2026!" }, 401);
            await failed.Json("/api/auth/register", HttpMethod.Post, new { name = "Overwrite", email, password = "ThirdPassword2026!" }, 409);
            check(true, "Verified account cannot be overwritten by registration or accessed with the abandoned password");
        }
        finally { settings.Enabled = false; mail.Fail = false; clock.Now = null; }
    }

    private static async Task PersistenceAsync(Action<bool, string> check)
    {
        await using var connection = new SqliteConnection("Data Source=:memory:"); await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDb>().UseSqlite(connection).Options;
        await using var db = new AppDb(options);
        await DatabaseMigrations.ApplyAsync(db);
        var user = new User { Name = "Preserved user", Email = "legacy@example.test" };
        var project = new Project { SellerId = user.Id, Title = "Сохранённый проект", Description = "Описание", Withdrawn = true, ReviewReason = "Old moderator hide", StackJson = "[\"React\"]" };
        db.Users.Add(user); db.Projects.Add(project); await db.SaveChangesAsync(); db.ChangeTracker.Clear();
        var baseline = (await db.Database.GetAppliedMigrationsAsync()).First();
        await db.GetService<IMigrator>().MigrateAsync(baseline);
        await db.Database.ExecuteSqlRawAsync("DROP TABLE \"__EFMigrationsHistory\"");
        await DatabaseMigrations.ApplyAsync(db); await DatabaseMigrations.ApplyAsync(db);
        var preserved = await db.Projects.SingleAsync();
        check(await db.Users.CountAsync() == 1 && preserved.Title == project.Title && preserved.ModerationHidden,
            "Legacy migration adoption preserves rows and keeps previous moderator hides restricted");
        check(await db.ProjectTags.AnyAsync(x => x.ProjectId == project.Id && x.Value == "react") && preserved.SearchText.Contains("сохранённый"),
            "Migration backfill rebuilds normalized search and technology tags");
        await using (var stale = new AppDb(options))
        {
            var staleProject = await stale.Projects.SingleAsync();
            preserved.Title = "Fresh change"; await db.SaveChangesAsync();
            staleProject.Title = "Lost update";
            try { await stale.SaveChangesAsync(); check(false, "Concurrent project mutation should fail"); }
            catch (DbUpdateConcurrencyException) { check(true, "Optimistic concurrency prevents a stale project update from overwriting changes"); }
        }
        var archivePath = Path.Combine(Path.GetTempPath(), "anybyte-hardening-" + Guid.NewGuid() + ".zip");
        try
        {
            using (var zip = ZipFile.Open(archivePath, ZipArchiveMode.Create))
            { using var writer = new StreamWriter(zip.CreateEntry("README.md").Open()); writer.Write("Fixture documentation"); }
            preserved.Source = "zip"; preserved.ArchivePath = archivePath; preserved.AuditScore = 7; preserved.AuditSummary = "Before failure";
            db.Audits.Add(new AuditRun { ProjectId = project.Id, UserId = user.Id, AiConsent = true,
                ResultJson = DataJson.Encode(new AuditCodeConsent(AuditCodeConsent.CurrentScope, DateTime.UtcNow, "wrong-commit", archivePath)) });
            await db.SaveChangesAsync();
            var configuration = new ConfigurationBuilder().Build();
            await new AuditProcessingService(db, null!, configuration, null!).ProcessNextAsync(default);
            db.ChangeTracker.Clear();
            check((await db.Audits.SingleAsync()).Status == "failed" && (await db.Projects.SingleAsync()).AuditScore == 7
                && (await db.Projects.SingleAsync()).AuditSummary == "Before failure", "Audit failure after static inspection does not persist partial project changes");
            db.FileDeletions.Add(new FileDeletion { Path = archivePath }); await db.SaveChangesAsync();
            await new FileCleanupService(db, Path.Combine(Path.GetTempPath(), "missing-uploads-" + Guid.NewGuid())).RunAsync(default);
            check(File.Exists(archivePath), "File cleanup refuses paths outside the upload directory");
        }
        finally { File.Delete(archivePath); }
        await using var pg = new PostgresAppDb(new DbContextOptionsBuilder<PostgresAppDb>().UseNpgsql("Host=localhost;Database=design;Username=design;Password=design").Options);
        var script = pg.GetService<IMigrator>().GenerateScript(options: MigrationsSqlGenerationOptions.Idempotent);
        check(script.Contains("IX_Projects_Search") && script.Contains("USING GIN") && script.Contains("RegistrationPending"),
            "PostgreSQL migration script includes full-text index, account changes and idempotent guards (no live PostgreSQL execution)");
        db.ChangeTracker.Clear();
        await db.GetService<IMigrator>().MigrateAsync(baseline);
        await db.Database.ExecuteSqlRawAsync("DROP TABLE \"__EFMigrationsHistory\"; ALTER TABLE \"Users\" ADD COLUMN \"UnknownLegacyColumn\" TEXT;");
        try { await DatabaseMigrations.ApplyAsync(db); check(false, "Unknown legacy schema must not be adopted"); }
        catch (InvalidOperationException error) when (error.Message.Contains("Legacy schema mismatch"))
        { check(true, "Migration adoption refuses an unknown legacy schema instead of marking it as compatible"); }
    }
}

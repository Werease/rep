using Anybyte.Data;
using Anybyte.Interface;
using Anybyte.Models;
using Anybyte.Servises;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Anybyte.GitHub.Tests;

public static class BanChecks
{
    public sealed class TestClock : TimeProvider
    {
        public DateTimeOffset? Now { get; set; }
        public override DateTimeOffset GetUtcNow() => Now ?? DateTimeOffset.UtcNow;
    }

    public static async Task RunAsync(IServiceProvider services, string origin, FakeGitHub github, TestClock clock, Action<bool, string> check)
    {
        const string password = "BanFixture2026!";
        const string reason = "Недостоверные сведения об исходном коде";
        Guid userId, adminId, projectId;
        await using (var scope = services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var admin = new User { Name = "Ban administrator", Email = "ban-admin@example.test", Role = "Admin" };
            var user = new User { Name = "Ban target", Email = "ban-user@example.test", GitHubId = "9011", GitHubLogin = "ban-target" };
            admin.PasswordHash = new PasswordHasher<User>().HashPassword(admin, password);
            user.PasswordHash = new PasswordHasher<User>().HashPassword(user, password);
            var project = new Project { SellerId = user.Id, Title = "Ban visibility fixture", Review = "approved", Source = "demo", RightsConfirmed = true };
            db.Users.AddRange(admin, user); db.Projects.Add(project);
            await db.SaveChangesAsync();
            userId = user.Id; adminId = admin.Id; projectId = project.Id;
        }
        using var adminBrowser = new BrowserClient(origin);
        using var existing = new BrowserClient(origin);
        using var fresh = new BrowserClient(origin);
        using var guest = new BrowserClient(origin);
        async Task Login(BrowserClient browser, string email) { await browser.Session(); await browser.Json("/api/auth/login", HttpMethod.Post, new { email, password }); await browser.Session(); }
        await Login(adminBrowser, "ban-admin@example.test");
        await Login(existing, "ban-user@example.test");
        await guest.Session();
        var endpoint = $"/api/admin/users/{userId}";
        object Ban(bool blocked = true, int? durationMinutes = 60, string suppliedReason = reason) => new { blocked, expectedBlocked = !blocked, durationMinutes, reason = suppliedReason };
        await guest.Json(endpoint, HttpMethod.Post, Ban(), expected: 401);
        await existing.Json(endpoint, HttpMethod.Post, Ban(), expected: 403);
        await adminBrowser.Json($"/api/admin/users/{adminId}", HttpMethod.Post, Ban(), expected: 400);
        await adminBrowser.Json(endpoint, HttpMethod.Post, Ban(durationMinutes: 0), expected: 400);
        await adminBrowser.Json(endpoint, HttpMethod.Post, Ban(durationMinutes: 525601), expected: 400);
        await adminBrowser.Json(endpoint, HttpMethod.Post, Ban(suppliedReason: "   "), expected: 400);
        await adminBrowser.Json(endpoint, HttpMethod.Post, new { reason }, expected: 400);
        check(true, "Ban changes require administrator rights, explicit status, valid duration and meaningful reason");
        // Both providers represent this instant exactly (PostgreSQL timestamps have microsecond precision).
        var start = DateTimeOffset.FromUnixTimeMilliseconds(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        clock.Now = start;
        try
        {
            await adminBrowser.Json(endpoint, HttpMethod.Post, Ban());
            await adminBrowser.Json(endpoint, HttpMethod.Post, Ban(), expected: 409);
            var session = (await existing.Session()).GetProperty("user");
            var ban = session.GetProperty("ban");
            check(session.GetProperty("blocked").GetBoolean() && ban.GetProperty("reason").GetString() == reason &&
                ban.GetProperty("until").GetDateTimeOffset() == start.AddHours(1) && ban.GetProperty("until").GetString()!.EndsWith("Z"),
                "Existing cookie remains signed in and exposes private ban reason and exact UTC expiry");
            var denied = await existing.Json("/api/favorites", expected: 403);
            check(denied.GetProperty("code").GetString() == "account_banned" && denied.GetProperty("ban").GetProperty("reason").GetString() == reason,
                "Authenticated blocked API requests return a recognizable restriction response");
            await existing.Json("/api/admin", expected: 403);
            await existing.Json("/api/conversations", HttpMethod.Post, new { projectId }, expected: 403);
            await existing.Json("/api/github/repositories", expected: 403);
            await existing.Json("/api/auth/register", HttpMethod.Post, new { name = "bypass", email = "bypass@example.test", password }, expected: 403);
            check(true, "A preserved banned session cannot use messaging, repository access, staff or registration endpoints");
            await fresh.Session();
            var wrong = await fresh.Json("/api/auth/login", HttpMethod.Post, new { email = "ban-user@example.test", password = "wrong-password" }, expected: 401);
            check(!wrong.ToString().Contains(reason) && (await guest.Session()).GetProperty("user").ValueKind == System.Text.Json.JsonValueKind.Null,
                "Ban details are not disclosed to guests or incorrect passwords");
            await Login(fresh, "ban-user@example.test");
            check((await fresh.Session()).GetProperty("user").GetProperty("blocked").GetBoolean(), "Correct password signs in a banned user to view the restriction screen");
            await fresh.Json("/api/auth/logout", HttpMethod.Post);
            check((await fresh.Session()).GetProperty("user").ValueKind == System.Text.Json.JsonValueKind.Null, "Banned users can sign out normally");
            var oldGithubId = github.UserId;
            github.UserId = 9011;
            try
            {
                var state = await fresh.Begin(github);
                var redirect = await fresh.Callback(state);
                check(redirect.AbsolutePath == "/profile" && (await fresh.Session()).GetProperty("user").GetProperty("blocked").GetBoolean(),
                    "Linked GitHub OAuth also signs in a banned user to show the reason and term");
            }
            finally { github.UserId = oldGithubId; }
            await guest.Json($"/api/projects/{projectId}", expected: 404);
            await guest.Json($"/api/users/{userId}", expected: 404);
            clock.Now = start.AddHours(1).AddTicks(-1);
            check((await existing.Session()).GetProperty("user").GetProperty("blocked").GetBoolean(), "Temporary ban remains active immediately before expiry");
            clock.Now = start.AddHours(1);
            check(!(await existing.Session()).GetProperty("user").GetProperty("blocked").GetBoolean(), "At the expiry instant API access restores without a new login");
            await existing.Json("/api/favorites");
            await guest.Json($"/api/projects/{projectId}");
            check(true, "Automatic expiry restores authenticated actions and public project visibility");
            await using (var scope = services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                check(await db.AdminLogs.CountAsync(x => x.Target == userId.ToString() && x.Action == "expire-ban") == 1 &&
                    await db.Notifications.AnyAsync(x => x.UserId == userId && x.Text.Contains("Срок блокировки истёк")), "Expiry is logged once and notifies the account");
            }
            await adminBrowser.Json(endpoint, HttpMethod.Post, Ban(durationMinutes: 1));
            clock.Now = clock.Now.Value.AddMinutes(1);
            await using (var scope = services.CreateAsyncScope())
                await scope.ServiceProvider.GetRequiredService<IUserBanService>().ExpireDueAsync();
            check(!(await existing.Session()).GetProperty("user").GetProperty("blocked").GetBoolean(), "Background expiry service restores access independently of a user request");
            await adminBrowser.Json(endpoint, HttpMethod.Post, Ban(durationMinutes: null));
            clock.Now = clock.Now.Value.AddDays(1);
            var indefinite = (await existing.Session()).GetProperty("user");
            check(indefinite.GetProperty("blocked").GetBoolean() && indefinite.GetProperty("ban").GetProperty("until").ValueKind == System.Text.Json.JsonValueKind.Null,
                "Indefinite bans never expire automatically");
            await adminBrowser.Json(endpoint, HttpMethod.Post, Ban(false, null, "Снятие после проверки обращения"));
            check(!(await existing.Session()).GetProperty("user").GetProperty("blocked").GetBoolean(), "Manual unban restores the existing session too");
        }
        finally { clock.Now = null; }
        await CheckUpgrade(check);
    }

    private static async Task CheckUpgrade(Action<bool, string> check)
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new AppDb(new DbContextOptionsBuilder<AppDb>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        var user = new User { Name = "Existing account", Email = "legacy@example.test", Blocked = true };
        db.Users.Add(user);
        db.AdminLogs.Add(new() { Action = "block", Target = user.Id.ToString(), Reason = "Historical ban reason" });
        await db.SaveChangesAsync();
        await db.Database.ExecuteSqlRawAsync("DROP TABLE UserBans");
        await BanSchemaUpgrade.ApplyAsync(db);
        await BanSchemaUpgrade.ApplyAsync(db);
        var ban = await new UserBanService(db, new RoleManagementLock(db), TimeProvider.System).GetAsync(user);
        check(await db.Users.CountAsync() == 1 && ban?.Reason == "Historical ban reason" && ban.Until == null,
            "Existing schema upgrades idempotently, preserves accounts and exposes historical indefinite ban reasons");
    }
}

using Anybyte.Data;
using Anybyte.Models;
using Anybyte.Servises;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Anybyte.GitHub.Tests;

public static class OwnerRoleChecks
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        foreach (var (name, role, blocked) in new[] { ("platform-owner", "Owner", false), ("platform-blocked-owner", "Owner", true),
            ("platform-target", "User", false), ("platform-backup", "User", false) })
        {
            var user = new User { Name = name, Email = name + "@example.test", Role = role, Blocked = blocked };
            user.PasswordHash = new PasswordHasher<User>().HashPassword(user, AdminRoleChecks.Password);
            db.Users.Add(user);
        }
        await db.SaveChangesAsync();
    }

    private static async Task LoginAsync(BrowserClient client, string name)
    {
        await client.Session();
        await client.Json("/api/auth/login", HttpMethod.Post, new { email = name + "@example.test", password = AdminRoleChecks.Password });
        await client.Session();
    }

    public static async Task RunAsync(IServiceProvider services, string origin, Action<bool, string> check)
    {
        Guid ownerId, targetId, backupId, adminId, blockedOwnerId;
        await using (var scope = services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var ids = await db.Users.ToDictionaryAsync(x => x.Email, x => x.Id);
            ownerId = ids["platform-owner@example.test"]; targetId = ids["platform-target@example.test"];
            backupId = ids["platform-backup@example.test"]; adminId = ids["role-admin@example.test"];
            blockedOwnerId = ids["platform-blocked-owner@example.test"];
        }
        using var owner = new BrowserClient(origin);
        using var admin = new BrowserClient(origin);
        using var moderator = new BrowserClient(origin);
        using var target = new BrowserClient(origin);
        using var backup = new BrowserClient(origin);
        await LoginAsync(owner, "platform-owner"); await LoginAsync(admin, "role-admin");
        await LoginAsync(moderator, "role-moderator"); await LoginAsync(target, "platform-target");
        string Endpoint(Guid id) => $"/api/admin/users/{id}/platform-role";
        object Change(string role, string expectedRole) => new { role, expectedRole, reason = "Platform owner integration check" };

        await owner.Json("/api/admin");
        check(true, "Owner inherits staff access to the administration panel");
        await admin.Json(Endpoint(targetId), HttpMethod.Put, Change("Admin", "User"), expected: 403);
        await moderator.Json(Endpoint(targetId), HttpMethod.Put, Change("Owner", "User"), expected: 403);
        await target.Json(Endpoint(targetId), HttpMethod.Put, Change("Owner", "User"), expected: 403);
        check(true, "Administrators, moderators and users cannot grant privileged roles");
        await admin.Json($"/api/admin/users/{ownerId}/role", HttpMethod.Put,
            new { role = "User", expectedRole = "User", reason = "Must reject owner through moderator endpoint" }, expected: 400);
        check(true, "Moderator management cannot bypass owner protection");
        await admin.Json($"/api/admin/users/{ownerId}", HttpMethod.Post, new { blocked = true, expectedBlocked = false, reason = "Must reject owner blocking" }, expected: 400);
        await owner.Json(Endpoint(ownerId), HttpMethod.Put, Change("Admin", "Owner"), expected: 409);
        await owner.Json($"/api/admin/users/{ownerId}", HttpMethod.Post, new { blocked = true, expectedBlocked = false, reason = "Must reject self blocking" }, expected: 400);
        check(true, "Last active owner cannot be demoted or blocked; blocked owners do not count as a backup");

        await owner.Json(Endpoint(targetId), HttpMethod.Put, Change("Admin", "User"), expected: 204);
        await target.Json("/api/admin", expected: 401);
        await LoginAsync(target, "platform-target");
        check((await target.Session()).GetProperty("user").GetProperty("role").GetString() == "Admin",
            "Owner appoints an administrator and old sessions are invalidated");
        await target.Json("/api/admin");
        await target.Json(Endpoint(backupId), HttpMethod.Put, Change("Owner", "User"), expected: 403);
        check(true, "Appointed administrator does not inherit owner privileges");

        Guid supportId;
        await using (var scope = services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var chat = new Conversation { BuyerId = backupId, SellerId = targetId, Support = true, Subject = "Role revocation support fixture" };
            db.Conversations.Add(chat);
            db.Messages.Add(new Message { ConversationId = chat.Id, SenderId = backupId, Text = "Support fixture message" });
            await db.SaveChangesAsync(); supportId = chat.Id;
        }
        await target.Json($"/api/conversations/{supportId}/messages");
        await owner.Json(Endpoint(targetId), HttpMethod.Put, Change("User", "Admin"), expected: 204);
        await target.Json("/api/admin", expected: 401);
        await LoginAsync(target, "platform-target");
        await target.Json("/api/admin", expected: 403);
        await target.Json($"/api/conversations/{supportId}/messages", expected: 404);
        check(!(await target.Json("/api/conversations")).EnumerateArray().Any(x => x.GetProperty("id").GetGuid() == supportId),
            "Revoked administrator loses staff access and access to assigned support conversations");
        await using (var scope = services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            check(await db.AdminLogs.CountAsync(x => x.Target == targetId.ToString() && (x.Action == "grant-admin" || x.Action == "revoke-admin")) == 2
                && await db.Notifications.AnyAsync(x => x.UserId == targetId && x.Text.Contains("администратора")),
                "Administrator changes are audited and the affected account is notified");
        }

        await owner.Json(Endpoint(backupId), HttpMethod.Put, Change("Owner", "User"), expected: 204);
        await LoginAsync(backup, "platform-backup");
        await backup.Json("/api/admin");
        check((await backup.Session()).GetProperty("user").GetProperty("role").GetString() == "Owner", "Owner can appoint a second active owner");
        await owner.Json($"/api/admin/users/{backupId}", HttpMethod.Post, new { blocked = true, expectedBlocked = false, reason = "Temporarily block backup owner in fixture" });
        await owner.Json(Endpoint(ownerId), HttpMethod.Put, Change("User", "Owner"), expected: 409);
        check(true, "A blocked backup cannot permit removal of the final active owner");
        await owner.Json($"/api/admin/users/{backupId}", HttpMethod.Post, new { blocked = false, expectedBlocked = true, reason = "Restore test backup owner" });
        await LoginAsync(backup, "platform-backup");

        var selfDemotions = await Task.WhenAll(owner.Status(Endpoint(ownerId), HttpMethod.Put, Change("Admin", "Owner")),
            backup.Status(Endpoint(backupId), HttpMethod.Put, Change("Admin", "Owner")));
        check(selfDemotions.Count(x => x == 204) == 1 && selfDemotions.Count(x => x == 409) == 1,
            "Concurrent self-demotions leave one active owner");
        bool originalIsOwner;
        await using (var scope = services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            check(await db.Users.CountAsync(x => x.Role == "Owner" && !x.Blocked) == 1, "Active-owner invariant holds after simultaneous role changes");
            originalIsOwner = (await db.Users.FindAsync(ownerId))!.Role == "Owner";
        }
        var remaining = originalIsOwner ? owner : backup;
        await remaining.Json(Endpoint(originalIsOwner ? backupId : ownerId), HttpMethod.Put, Change("Owner", "Admin"), expected: 204);
        await LoginAsync(owner, "platform-owner"); await LoginAsync(backup, "platform-backup");
        var crossDemotions = await Task.WhenAll(owner.Status(Endpoint(backupId), HttpMethod.Put, Change("Admin", "Owner")),
            backup.Status(Endpoint(ownerId), HttpMethod.Put, Change("Admin", "Owner")));
        check(crossDemotions.Count(x => x == 204) == 1 && crossDemotions.All(x => x is 204 or 401 or 403 or 409),
            "Concurrent cross-demotions recheck the acting owner's rights after acquiring the lock");
        await using (var scope = services.CreateAsyncScope())
            check(await scope.ServiceProvider.GetRequiredService<AppDb>().Users.CountAsync(x => x.Role == "Owner" && !x.Blocked) == 1,
                "Concurrent privileged requests cannot remove all active owners");
    }

    public static async Task CheckBootstrapAsync(Action<bool, string> check)
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new AppDb(new DbContextOptionsBuilder<AppDb>().UseSqlite(connection).Options);
        await DatabaseMigrations.ApplyAsync(db);
        var existing = new User { Name = "Existing owner fixture", Email = "existing-owner@example.test", PasswordHash = "unchanged-hash", Role = "User" };
        var other = new User { Name = "Other account", Email = "other-account@example.test", Role = "Admin" };
        db.Users.AddRange(existing, other); await db.SaveChangesAsync();
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Demo:Enabled"] = "false" }).Build();
        var initializer = new DatabaseInitializer(db, config, new RoleManagementLock(db), new UserBanService(db, new RoleManagementLock(db), TimeProvider.System));
        await initializer.InitializeAsync();
        check(!await db.Users.AnyAsync(x => x.Role == "Owner"), "Existing administrators are not silently promoted during startup");
        config["BootstrapOwner:Email"] = existing.Email;
        await initializer.InitializeAsync();
        check(existing.Role == "Owner" && existing.PasswordHash == "unchanged-hash" && await db.Users.CountAsync() == 2,
            "Bootstrap appoints the explicitly configured existing account without resetting its credentials");
        config["BootstrapOwner:Email"] = other.Email;
        await initializer.InitializeAsync();
        check(other.Role == "Admin" && await db.AdminLogs.CountAsync(x => x.Action == "bootstrap-owner") == 1,
            "Bootstrap is one-time and cannot replace an existing owner on restart");
    }
}

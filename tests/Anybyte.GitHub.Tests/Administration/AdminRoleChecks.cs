using Anybyte.Data;
using Anybyte.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Json;

namespace Anybyte.GitHub.Tests;

public static class AdminRoleChecks
{
    public const string Password = "RoleFixture2026!";

    public static async Task SeedAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        foreach (var (name, role, blocked) in new[] { ("role-admin", "Admin", false), ("role-other-admin", "Admin", false),
            ("role-moderator", "Moderator", false), ("role-user", "User", false), ("role-blocked", "User", true) })
        {
            var user = new User { Name = name, Email = name + "@example.test", Role = role, Blocked = blocked };
            user.PasswordHash = new PasswordHasher<User>().HashPassword(user, Password);
            db.Users.Add(user);
        }
        await db.SaveChangesAsync();
    }

    private static async Task LoginAsync(BrowserClient client, string name)
    {
        await client.Session();
        await client.Json("/api/auth/login", HttpMethod.Post, new { email = name + "@example.test", password = Password });
        await client.Session();
    }

    public static async Task RunAsync(IServiceProvider services, string origin, Action<bool, string> check)
    {
        Guid adminId, otherAdminId, userId, blockedId;
        await using (var scope = services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var ids = await db.Users.Where(x => x.Email.StartsWith("role-")).ToDictionaryAsync(x => x.Email, x => x.Id);
            adminId = ids["role-admin@example.test"];
            otherAdminId = ids["role-other-admin@example.test"];
            userId = ids["role-user@example.test"];
            blockedId = ids["role-blocked@example.test"];
        }
        using var admin = new BrowserClient(origin);
        using var moderator = new BrowserClient(origin);
        using var user = new BrowserClient(origin);
        using var guest = new BrowserClient(origin);
        await LoginAsync(admin, "role-admin");
        await LoginAsync(moderator, "role-moderator");
        await LoginAsync(user, "role-user");
        object Change(string role = "Moderator", string expectedRole = "User", string reason = "Role management integration check") => new { role, expectedRole, reason };
        var endpoint = $"/api/admin/users/{userId}/role";

        await guest.Session();
        await guest.Json(endpoint, HttpMethod.Put, Change(), expected: 401);
        check(true, "Anonymous visitors cannot change roles");
        await user.Json(endpoint, HttpMethod.Put, Change(), expected: 403);
        check(true, "Users cannot promote themselves");
        await moderator.Json(endpoint, HttpMethod.Put, Change(), expected: 403);
        check(true, "Moderators cannot assign moderators");
        await admin.Json(endpoint, HttpMethod.Put, Change("Admin"), expected: 400);
        check(true, "Role endpoint cannot grant administrator privileges");
        await admin.Json($"/api/admin/users/{adminId}/role", HttpMethod.Put, Change(), expected: 400);
        await admin.Json($"/api/admin/users/{otherAdminId}/role", HttpMethod.Put, Change(), expected: 400);
        check(true, "Own and other administrator roles cannot be changed");
        await admin.Json(endpoint, HttpMethod.Put, Change(reason: "   "), expected: 400);
        await admin.Json(endpoint, HttpMethod.Put, Change(reason: " a "), expected: 400);
        check(true, "A meaningful reason is required for role changes");
        await admin.Json($"/api/admin/users/{blockedId}/role", HttpMethod.Put, Change(), expected: 409);
        check(true, "Blocked users cannot be appointed moderators");
        await admin.Json($"/api/admin/users/{Guid.NewGuid()}/role", HttpMethod.Put, Change(), expected: 404);
        check(true, "Unknown user cannot receive a role");

        using (var http = new HttpClient(new HttpClientHandler { CookieContainer = admin.Cookies, UseProxy = false }))
        using (var response = await http.PutAsJsonAsync(origin + endpoint, Change()))
            check((int)response.StatusCode == 400, "Role changes require an anti-forgery token");

        await admin.Json(endpoint, HttpMethod.Put, Change(), expected: 204);
        await using (var scope = services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            check((await db.Users.FindAsync(userId))!.Role == "Moderator", "Administrator appoints a moderator in persistent storage");
            var log = await db.AdminLogs.SingleAsync(x => x.Target == userId.ToString() && x.Action == "grant-moderator");
            check(log.ActorId == adminId && log.Reason.Contains("User → Moderator") && log.Reason.Contains("Role management integration check"),
                "Appointment audit records actor, target, transition and reason");
            check(await db.Notifications.AnyAsync(x => x.UserId == userId && x.Text.Contains("роль модератора")),
                "The affected user receives a role notification");
        }
        await admin.Json(endpoint, HttpMethod.Put, Change(), expected: 409);
        check(true, "Stale or duplicate role changes are rejected");
        await user.Json("/api/admin", expected: 401);
        check(true, "Old session is invalidated after appointment");
        await LoginAsync(user, "role-user");
        await user.Json("/api/admin");
        check((await user.Session()).GetProperty("user").GetProperty("role").GetString() == "Moderator",
            "A new session receives moderator access");
        await user.Json(endpoint, HttpMethod.Put, Change("User", "Moderator"), expected: 403);
        check(true, "Appointed moderators cannot manage roles");
        await admin.Json(endpoint, HttpMethod.Put, Change("User", "User"), expected: 409);
        check(true, "Role updates check the version shown to the administrator");
        await admin.Json(endpoint, HttpMethod.Put, Change("User", "Moderator"), expected: 204);
        await user.Json("/api/admin", expected: 401);
        await LoginAsync(user, "role-user");
        await user.Json("/api/admin", expected: 403);
        check(true, "Revocation removes staff access from old and new sessions");
        await using (var scope = services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            check((await db.Users.FindAsync(userId))!.Role == "User"
                && await db.AdminLogs.CountAsync(x => x.Target == userId.ToString() && (x.Action == "grant-moderator" || x.Action == "revoke-moderator")) == 2,
                "Revocation is persisted and rejected changes create no duplicate audit entries");
            await db.Users.Where(x => x.Id == blockedId).ExecuteUpdateAsync(set => set.SetProperty(x => x.Role, "Moderator"));
        }
        await admin.Json($"/api/admin/users/{blockedId}/role", HttpMethod.Put, Change("User", "Moderator"), expected: 204);
        check(true, "Administrator can revoke a blocked moderator's role");
    }
}

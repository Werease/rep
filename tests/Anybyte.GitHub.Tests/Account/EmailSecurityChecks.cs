using Anybyte.Configuration;
using Anybyte.Data;
using Anybyte.Models;
using Anybyte.Servises;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace Anybyte.GitHub.Tests;

public static class EmailSecurityChecks
{
    public static async Task RunAsync(IServiceProvider services, string origin, FakeGitHub github, BanChecks.TestClock clock, FakeEmailSender mail, Action<bool, string> check)
    {
        await using (var upgrade = new SqliteConnection("Data Source=:memory:"))
        {
            await upgrade.OpenAsync();
            await using var db = new AppDb(new DbContextOptionsBuilder<AppDb>().UseSqlite(upgrade).Options);
            await db.Database.ExecuteSqlRawAsync("CREATE TABLE Users (Id TEXT PRIMARY KEY); INSERT INTO Users VALUES ('existing');");
            await AccountSecuritySchema.ApplyAsync(db);
            await AccountSecuritySchema.ApplyAsync(db);
            using var command = upgrade.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM Users";
            check(Convert.ToInt64(await command.ExecuteScalarAsync()) == 1 && await db.EmailChallenges.CountAsync() == 0,
                "Email schema upgrade is repeatable and preserves existing database rows");
        }
        var settings = services.GetRequiredService<IOptions<EmailOptions>>().Value;
        var originalGitHubId = github.UserId;
        const string password = "EmailSecurity2026!";
        const string newPassword = "NewEmailSecurity2026!";
        const string email = "mail-user@example.test";
        Guid id;
        await using (var scope = services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var user = new User { Name = "Email test", Email = email };
            user.PasswordHash = new PasswordHasher<User>().HashPassword(user, password);
            db.Users.Add(user); await db.SaveChangesAsync(); id = user.Id;
        }
        void Tick(int minutes = 2) => clock.Now = (clock.Now ?? DateTimeOffset.UtcNow).AddMinutes(minutes);
        async Task LoginStart(BrowserClient browser, string address = email, string pwd = password)
        {
            await browser.Session();
            var response = await browser.Json("/api/auth/login", HttpMethod.Post, new { email = address, password = pwd });
            check(response.GetProperty("requiresCode").GetBoolean() && !(response.ToString().Contains("codeHash")), "Correct password starts a challenge without exposing its secret");
            check((await browser.Session()).GetProperty("user").ValueKind == JsonValueKind.Null, "Password alone does not issue an authenticated session");
        }
        async Task Confirm(BrowserClient browser, string? code = null, int expected = 200) =>
            _ = await browser.Json("/api/security/confirm", HttpMethod.Post, new { code = code ?? mail.Last.Code }, expected);
        try
        {
            settings.Enabled = true; settings.RequireGitHubCode = true;
            settings.Username = "noreply@any-byte.ru"; settings.Password = "fixture-only";
            Tick();
            using var first = new BrowserClient(origin);
            await first.Session();
            var count = mail.Letters.Count;
            await first.Json("/api/auth/login", HttpMethod.Post, new { email, password = "wrong" }, 401);
            check(mail.Letters.Count == count, "Incorrect password sends no email");
            await LoginStart(first);
            var code = mail.Last.Code;
            check(code.Length == 6 && mail.Last.Recipient == email, "Six-digit login code is sent to the account address");
            using var outsider = new BrowserClient(origin);
            await outsider.Session();
            await Confirm(outsider, code, 400);
            check(true, "A code from another browser cannot be redeemed without its bound cookie");
            using (var raw = new HttpClient())
            {
                var response = await raw.PostAsync(origin + "/api/security/confirm", System.Net.Http.Json.JsonContent.Create(new { code }));
                check((int)response.StatusCode == 400, "Code confirmation rejects requests without CSRF protection");
            }
            await using (var scope = services.CreateAsyncScope())
            {
                var flow = await scope.ServiceProvider.GetRequiredService<AppDb>().EmailChallenges.SingleAsync(x => x.UserId == id && x.UsedAt == null);
                check(flow.CodeHash.Length == 64 && flow.CodeHash != code && flow.BrowserHash.Length == 64,
                    "Database stores a keyed code digest and browser digest, never the plaintext code");
            }
            await first.Json("/api/security/resend", HttpMethod.Post, new { }, 429);
            check(true, "Resend is rate limited per account");
            Tick();
            await first.Json("/api/security/resend", HttpMethod.Post, new { });
            var replacement = mail.Last.Code;
            if (replacement != code) await Confirm(first, code, 400);
            await Confirm(first, replacement);
            check((await first.Session()).GetProperty("user").GetProperty("id").GetGuid() == id, "Fresh code creates the authenticated session");
            await Confirm(first, replacement, 400);
            check(true, "A successful code cannot be replayed");

            Tick();
            using var second = new BrowserClient(origin);
            await LoginStart(second);
            await Confirm(second); await second.Session();
            await first.Session();
            await first.Json("/api/security/password", HttpMethod.Post, new { currentPassword = "wrong", newPassword }, 400);
            check(true, "Changing a password requires the current password");
            Tick();
            await first.Json("/api/security/password", HttpMethod.Post, new { currentPassword = password, newPassword });
            await using (var scope = services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var user = await db.Users.FindAsync(id);
                var flow = await db.EmailChallenges.SingleAsync(x => x.UserId == id && x.UsedAt == null);
                check(new PasswordHasher<User>().VerifyHashedPassword(user!, user!.PasswordHash, password) != PasswordVerificationResult.Failed
                    && flow.ProtectedPayload != null && !flow.ProtectedPayload.Contains(newPassword),
                    "Password remains unchanged until confirmation; pending change is protected at rest");
            }
            await Confirm(first);
            check((await first.Session()).GetProperty("user").GetProperty("id").GetGuid() == id &&
                (await second.Session()).GetProperty("user").ValueKind == JsonValueKind.Null,
                "Password change reissues this session and revokes other devices");
            await second.Json("/api/auth/login", HttpMethod.Post, new { email, password }, 401);
            check(true, "Old password no longer authenticates after the confirmed change");

            Tick();
            const string newEmail = "new-mail-user@example.test";
            using var beforeEmailChange = new BrowserClient(origin);
            foreach (System.Net.Cookie cookie in first.Cookies.GetCookies(new Uri(origin + "/api/session")))
                beforeEmailChange.Cookies.Add(new Uri(origin), new System.Net.Cookie(cookie.Name, cookie.Value, cookie.Path));
            await beforeEmailChange.Session();
            await first.Json("/api/security/email", HttpMethod.Post, new { currentPassword = newPassword, email = newEmail });
            check(mail.Last.Recipient == email, "Email change first sends a code to the old address");
            var oldEmailCode = mail.Last.Code;
            var next = await first.Json("/api/security/confirm", HttpMethod.Post, new { code = oldEmailCode });
            check(next.GetProperty("purpose").GetString() == "change-email-new" && mail.Last.Recipient == newEmail &&
                (await first.Session()).GetProperty("user").GetProperty("email").GetString() == email,
                "Old-address proof sends a separate code to the new address without changing the account yet");
            await Confirm(first);
            check((await first.Session()).GetProperty("user").GetProperty("email").GetString() == newEmail, "Email changes only after both addresses have been confirmed");
            check((await beforeEmailChange.Session()).GetProperty("user").ValueKind == JsonValueKind.Null,
                "Email change also revokes previously valid sessions on other devices");

            Tick();
            using var locked = new BrowserClient(origin);
            await LoginStart(locked, newEmail, newPassword);
            var correct = mail.Last.Code;
            var wrong = correct == "000000" ? "111111" : "000000";
            for (var i = 0; i < 5; i++) await Confirm(locked, wrong, 400);
            await Confirm(locked, correct, 400);
            check(true, "Five incorrect attempts invalidate even the correct code");
            Tick();
            await LoginStart(locked, newEmail, newPassword);
            correct = mail.Last.Code;
            Tick(11);
            await Confirm(locked, correct, 400);
            check(true, "An expired code cannot create a session");

            Tick();
            mail.Fail = true;
            await locked.Json("/api/auth/login", HttpMethod.Post, new { email = newEmail, password = newPassword }, 503);
            check((await locked.Session()).GetProperty("user").ValueKind == JsonValueKind.Null, "SMTP failure fails closed without a login session");
            mail.Fail = false;
            Tick();
            settings.Password = "";
            await locked.Json("/api/auth/login", HttpMethod.Post, new { email = newEmail, password = newPassword }, 503);
            settings.Password = "fixture-only";
            check(true, "Enabled email authentication cannot silently fall back when SMTP is unconfigured");

            Tick();
            using var registered = new BrowserClient(origin);
            await registered.Session();
            await registered.Json("/api/auth/register", HttpMethod.Post, new { email = "mail-register@example.test", name = "New member", password });
            check(mail.Last.HtmlBody.Contains("Добро пожаловать в Anybyte.") && !mail.Last.Body.Contains("С возвращением."),
                "New registration receives a welcome email rather than a returning-user greeting");
            check((await registered.Session()).GetProperty("user").ValueKind == JsonValueKind.Null, "Registration also waits for proof of the email address");
            Tick();
            await registered.Json("/api/security/resend", HttpMethod.Post, new { });
            check(mail.Last.Subject == "Anybyte — Добро пожаловать в Anybyte" && mail.Last.Body.Contains("завершения регистрации"),
                "Resending a registration code keeps the welcome template");
            await Confirm(registered);
            await registered.Session();

            github.UserId = 990012;
            using var oauth = new BrowserClient(origin);
            await oauth.Session();
            var state = await oauth.Begin(github);
            var redirect = await oauth.Callback(state);
            check(redirect.AbsolutePath == "/auth/email" && (await oauth.Session()).GetProperty("user").ValueKind == JsonValueKind.Null,
                "GitHub OAuth cannot bypass enabled email verification");
            var pending = await oauth.Json("/api/security/pending");
            check(pending.GetProperty("emailRequired").GetBoolean(), "GitHub accounts with a synthetic email must enrol a real address");
            await oauth.Json("/api/security/enrol-email", HttpMethod.Post, new { email = newEmail }, 409);
            await oauth.Json("/api/security/enrol-email", HttpMethod.Post, new { email = "oauth-mail@example.test" });
            await Confirm(oauth);
            var oauthUser = (await oauth.Session()).GetProperty("user");
            check(oauthUser.GetProperty("email").GetString() == "oauth-mail@example.test" && !oauthUser.GetProperty("hasPassword").GetBoolean(),
                "Verified email enrolment preserves a passwordless GitHub account");
            Tick();
            await oauth.Json("/api/security/password", HttpMethod.Post, new { currentPassword = "", newPassword });
            await Confirm(oauth);
            check((await oauth.Session()).GetProperty("user").GetProperty("hasPassword").GetBoolean(), "GitHub-only users can set a first password with email proof");
            Tick();
            await oauth.Json("/api/security/email", HttpMethod.Post, new { currentPassword = newPassword, email = newEmail }, 409);
            check(true, "Email change cannot take an address belonging to another account");

            await using (var scope = services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var user = await db.Users.FindAsync(id); user!.Blocked = true;
                db.UserBans.Add(new() { UserId = id, Reason = "Email fixture ban", StartedAt = DateTime.UtcNow });
                await db.SaveChangesAsync();
            }
            Tick();
            using var banned = new BrowserClient(origin);
            await LoginStart(banned, newEmail, newPassword);
            await Confirm(banned);
            check((await banned.Session()).GetProperty("user").GetProperty("blocked").GetBoolean(), "Banned users see their restriction after email verification; verification does not lift it");
            await banned.Json("/api/security/password", HttpMethod.Post, new { currentPassword = newPassword, newPassword = password }, 403);

            Tick();
            using var simultaneous = new BrowserClient(origin);
            await LoginStart(simultaneous, "mail-register@example.test", password);
            check(mail.Last.HtmlBody.Contains("С возвращением.") && !mail.Last.Subject.Contains("Добро пожаловать"),
                "A later login to the registered account receives the returning-user email");
            var results = await Task.WhenAll(simultaneous.Status("/api/security/confirm", HttpMethod.Post, new { code = mail.Last.Code }),
                simultaneous.Status("/api/security/confirm", HttpMethod.Post, new { code = mail.Last.Code }));
            check(results.Count(x => x == 200) == 1 && results.Count(x => x == 400) == 1, "Concurrent confirmation consumes a code exactly once");
            Tick();
            await LoginStart(simultaneous, "mail-register@example.test", password);
            var cancelledCode = mail.Last.Code;
            await simultaneous.Json("/api/auth/logout", HttpMethod.Post, new { });
            await simultaneous.Session();
            await Confirm(simultaneous, cancelledCode, 400);
            check(true, "Logout cancels pending email verification as well as the login session");

            using var recovery = new BrowserClient(origin);
            await recovery.Session();
            const string recoveryPath = "/api/security/recovery/";
            var address = "mail-register@example.test";
            var recoveredPassword = new { newPassword = "Recovered-Password-2026" };
            Task<JsonElement> Recover(string path, object body, int status = 204) =>
                recovery.Json(recoveryPath + path, HttpMethod.Post, body, status);
            var before = mail.Letters.Count;
            await Recover("start", new { email = "missing@example.test" });
            check(mail.Letters.Count == before, "Unknown address gets the same public response without a recovery email");
            Tick();
            await Recover("start", new { email = address.ToUpperInvariant() });
            var recoveryCode = mail.Last.Code;
            check(mail.Last.Recipient == address && mail.Last.Subject.Contains("восстановления"), "Recovery code sent to the stored address");
            await Recover("password", recoveredPassword, 400);
            var wrongCode = recoveryCode == "123456" ? "654321" : "123456";
            for (var i = 0; i < 5; i++) await Recover("verify", new { code = wrongCode }, 400);
            await Recover("verify", new { code = recoveryCode }, 400);
            Tick();
            await Recover("start", new { email = address });
            Tick(11);
            await Recover("verify", new { code = mail.Last.Code }, 400);
            await Recover("start", new { email = address });
            var proof = new { code = mail.Last.Code };
            await outsider.Json(recoveryPath + "verify", HttpMethod.Post, proof, 400);
            await Recover("verify", proof);
            await Recover("verify", proof, 400);
            check((await recovery.Session()).GetProperty("user").ValueKind == JsonValueKind.Null, "Verified reset code alone does not authenticate");
            await Recover("password", new { newPassword = "short" }, 400);
            await Recover("password", recoveredPassword);
            check((await recovery.Session()).GetProperty("user").GetProperty("email").GetString() == address, "Setting the new password signs in the verified user");
            await Recover("password", recoveredPassword, 400);
            check((await registered.Session()).GetProperty("user").ValueKind == JsonValueKind.Null, "Password recovery revokes other signed-in sessions");
            await registered.Json("/api/auth/login", HttpMethod.Post, new { email = address, password }, 401);
            Tick();
            await LoginStart(registered, address, recoveredPassword.newPassword);
            await Confirm(registered);
            check((await registered.Session()).GetProperty("user").GetProperty("email").GetString() == address, "Recovered password works through normal sign-in");
        }
        finally { settings.Enabled = false; mail.Fail = false; github.UserId = originalGitHubId; clock.Now = null; }
    }
}

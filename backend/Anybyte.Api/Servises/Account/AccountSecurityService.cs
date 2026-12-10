using Anybyte.Contracts;
using Anybyte.Data;
using Anybyte.Exceptions;
using Anybyte.Interface;
using Anybyte.Mappings;
using Anybyte.Models;
using Anybyte.Validation;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Anybyte.EmailTemplates;
using Anybyte.Configuration;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Anybyte.Servises;

public sealed partial class AccountSecurityService(
    AppDb db, IAccessService access, ISessionService session, IUserBanService bans,
    IEmailSender sender, IDatabaseLock writeLock, IDataProtectionProvider protection,
    IOptions<EmailOptions> options, IHttpContextAccessor accessor, IWebHostEnvironment environment,
    TimeProvider clock) : IAccountSecurityService
{
    private const string CookieName = "anybyte.email-flow";
    private sealed record Payload(string? Email = null, string? PasswordHash = null, string? Name = null);
    private HttpContext Context => accessor.HttpContext ?? throw new InvalidOperationException("HTTP context unavailable");
    private DateTime Now => clock.GetUtcNow().UtcDateTime;
    private IDataProtector Protector => protection.CreateProtector("anybyte.security-payload.v1");
    private CookieOptions Cookie => new() { Path = "/api", HttpOnly = true, SameSite = SameSiteMode.Lax,
        Secure = !environment.IsDevelopment(), MaxAge = TimeSpan.FromMinutes(10) };
    public bool Enabled => options.Value.Enabled;
    public bool RequireGitHubCode => options.Value.RequireGitHubCode;
    private void Configured()
    {
        if (!options.Value.IsConfigured) throw new ApiException(503, "Почтовая проверка недоступна. Обратитесь в поддержку.");
        Context.Response.Headers.CacheControl = "no-store";
    }
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    private static string CodeHash(Guid id, string code, string nonce) => Convert.ToHexString(
        HMACSHA256.HashData(Encoding.UTF8.GetBytes(nonce), Encoding.UTF8.GetBytes($"{id}:{code}")));
    private static bool Equal(string a, string b) => CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));
    private static bool RealEmail(string email) => MailAddress.TryCreate(email, out var address)
        && address.Address == email && !email.EndsWith(".local", StringComparison.OrdinalIgnoreCase) && !email.Any(char.IsControl);
    private Task<Guid?> Version(User user) => db.AccountSecurity.AsNoTracking().Where(x => x.UserId == user.Id).Select(x => (Guid?)x.Version).SingleOrDefaultAsync();
    private async Task<string> Fingerprint(User user) => CredentialFingerprint.For(user, await Version(user));
    private EmailFlowResponse Response(EmailChallenge flow) => new(true, flow.Purpose,
        flow.Purpose == "enrol" ? null : flow.Email[..1] + "***@" + flow.Email.Split('@')[1],
        DateTime.SpecifyKind(flow.ExpiresAt, DateTimeKind.Utc), flow.Purpose == "enrol", options.Value.From);

    private async Task<(EmailChallenge Flow, User User, string Nonce)> CurrentAsync(string? recoveryStage = null)
    {
        var parts = Context.Request.Cookies[recoveryStage == null ? CookieName : RecoveryCookie]?.Split('.');
        if (parts?.Length != 2 || !Guid.TryParseExact(parts[0], "N", out var id) || parts[1].Length != 43)
            throw new ApiException(400, "Сессия подтверждения истекла. Начните заново.");
        var flow = await db.EmailChallenges.FindAsync(id);
        if (recoveryStage != null ? flow?.Purpose != recoveryStage : flow?.Purpose is RecoveryCode or RecoveryVerified)
            throw new ApiException(400, "Начните подтверждение заново.");
        if (flow == null || flow.UsedAt != null || flow.ExpiresAt <= Now || flow.Attempts >= 5 || !Equal(flow.BrowserHash, Hash(parts[1])))
            throw new ApiException(400, "Код истёк, уже использован или исчерпаны попытки. Начните заново.");
        var user = await db.Users.FindAsync(flow.UserId) ?? throw new ApiException(400, "Сессия подтверждения недействительна.");
        await db.Entry(user).ReloadAsync();
        if (!Equal(flow.CredentialHash, await Fingerprint(user)))
            throw new ApiException(400, "Данные аккаунта изменились. Начните заново.");
        if (flow.Purpose.StartsWith("change-") && (access.UserId != user.Id || user.Blocked))
            throw new ApiException(403, "Войдите в аккаунт заново.");
        return (flow, user, parts[1]);
    }

    public Task<EmailFlowResponse> StartLoginAsync(User user) => StartSignInAsync(user, user.RegistrationPending ? "register" : "login");
    public async Task<EmailFlowResponse> StartRegistrationAsync(User user, string? passwordHash = null, string? name = null)
    {
        Configured();
        await session.SignOutAsync();
        return await IssueAsync(user, "register", user.Email, passwordHash == null ? null : Protector.Protect(JsonSerializer.Serialize(new Payload(PasswordHash: passwordHash, Name: name))));
    }

    private async Task<EmailFlowResponse> StartSignInAsync(User user, string purpose)
    {
        Configured();
        await session.SignOutAsync();
        return await IssueAsync(user, RealEmail(user.Email) ? purpose : "enrol", user.Email);
    }
    public async Task<EmailFlowResponse> PendingAsync()
    {
        Configured();
        return Response((await CurrentAsync()).Flow);
    }
    public async Task CancelAsync()
    {
        var parts = Context.Request.Cookies[CookieName]?.Split('.');
        if (parts?.Length == 2 && Guid.TryParseExact(parts[0], "N", out var id) && parts[1].Length == 43)
        {
            var browserHash = Hash(parts[1]);
            await db.EmailChallenges.Where(x => x.Id == id && x.BrowserHash == browserHash && x.UsedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.UsedAt, Now));
        }
        Context.Response.Cookies.Delete(CookieName, Cookie);
    }
    private async Task<string> AvailableEmail(string email, Guid userId)
    {
        email = email.Trim().ToLowerInvariant();
        if (!RealEmail(email)) throw new ApiException(400, "Укажите действующий email.");
        if (await db.Users.AnyAsync(x => x.Email == email && x.Id != userId))
            throw new ApiException(409, "Этот email недоступен.");
        return email;
    }
    private static void Password(User user, string password)
    {
        if (user.PasswordHash.Length > 0 && new PasswordHasher<User>().VerifyHashedPassword(user, user.PasswordHash, password) == PasswordVerificationResult.Failed)
            throw new ApiException(400, "Неверный текущий пароль.");
    }
    public async Task<EmailFlowResponse> EnrolEmailAsync(ChangeEmailRequest request)
    {
        RequestValidator.Validate(request);
        Configured();
        var (flow, user, _) = await CurrentAsync();
        if (flow.Purpose != "enrol") throw new ApiException(400, "Сначала начните вход через GitHub.");
        var email = await AvailableEmail(request.Email, user.Id);
        return await IssueAsync(user, "enrol-confirm", email, Protector.Protect(JsonSerializer.Serialize(new Payload(email))), true);
    }
    public async Task<EmailFlowResponse> ChangePasswordAsync(ChangePasswordRequest request)
    {
        RequestValidator.Validate(request);
        Configured();
        var user = await access.GetCurrentUserAsync();
        Password(user, request.CurrentPassword);
        if (!RealEmail(user.Email)) throw new ApiException(409, "Войдите через GitHub заново и подтвердите email.");
        var hash = new PasswordHasher<User>().HashPassword(user, request.NewPassword);
        return await IssueAsync(user, "change-password", user.Email, Protector.Protect(JsonSerializer.Serialize(new Payload(PasswordHash: hash))));
    }
    public async Task<EmailFlowResponse> ChangeEmailAsync(ChangeEmailRequest request)
    {
        RequestValidator.Validate(request);
        Configured();
        var user = await access.GetCurrentUserAsync();
        Password(user, request.CurrentPassword);
        if (!RealEmail(user.Email)) throw new ApiException(409, "Войдите через GitHub заново и подтвердите email.");
        var email = await AvailableEmail(request.Email, user.Id);
        if (email == user.Email) throw new ApiException(400, "Укажите новый email.");
        return await IssueAsync(user, "change-email-old", user.Email, Protector.Protect(JsonSerializer.Serialize(new Payload(email))));
    }
    public async Task<EmailFlowResponse> ResendAsync()
    {
        Configured();
        var (flow, user, _) = await CurrentAsync();
        if (flow.Purpose == "enrol") throw new ApiException(400, "Сначала укажите email.");
        return await IssueAsync(user, flow.Purpose, flow.Email, flow.ProtectedPayload);
    }

    private async Task<EmailFlowResponse> IssueAsync(User user, string purpose, string email, string? payload = null, bool transition = false)
    {
        var now = Now;
        var nonce = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var code = RandomNumberGenerator.GetInt32(1000000).ToString("D6");
        var flow = new EmailChallenge { UserId = user.Id, Purpose = purpose, Email = email, BrowserHash = Hash(nonce),
            CredentialHash = await Fingerprint(user), ProtectedPayload = payload, CreatedAt = now, ExpiresAt = now.AddMinutes(10) };
        flow.CodeHash = CodeHash(flow.Id, code, nonce);
        await using (var transaction = await writeLock.AcquireAsync("email-issue", "quota", Context.RequestAborted))
        {
            await writeLock.LockAsync("email-confirm", user.Id.ToString(), Context.RequestAborted);
            var accountFlows = db.EmailChallenges.Where(x => x.UserId == user.Id);
            accountFlows = purpose == RecoveryCode ? accountFlows.Where(x => x.Purpose == RecoveryCode || x.Purpose == RecoveryVerified)
                : accountFlows.Where(x => x.Purpose != RecoveryCode && x.Purpose != RecoveryVerified);
            if (!transition && await accountFlows.AnyAsync(x => x.CreatedAt > now.AddSeconds(-60)))
                throw new ApiException(429, "Новый код можно запросить через минуту.");
            if (await accountFlows.CountAsync(x => x.CreatedAt > now.AddHours(-1)) >= 10 ||
                await db.EmailChallenges.CountAsync(x => x.Purpose != "enrol" && x.CreatedAt > now.AddMinutes(-5)) >= 30)
                throw new ApiException(429, "Лимит писем исчерпан. Повторите позже.");
            var previous = db.EmailChallenges.Where(x => x.UserId == user.Id && x.UsedAt == null);
            previous = purpose == RecoveryCode ? previous.Where(x => x.Purpose == RecoveryCode)
                : previous.Where(x => x.Purpose != RecoveryCode && x.Purpose != RecoveryVerified);
            await previous.ExecuteUpdateAsync(s => s.SetProperty(x => x.UsedAt, now));
            db.EmailChallenges.Add(flow);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        try
        {
            if (purpose != "enrol")
            {
                await sender.SendAsync(email, SecurityCodeEmail.Create(purpose, code), Context.RequestAborted);
            }
        }
        catch
        {
            await db.EmailChallenges.Where(x => x.Id == flow.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.UsedAt, Now));
            throw;
        }
        Context.Response.Cookies.Append(purpose == RecoveryCode ? RecoveryCookie : CookieName, $"{flow.Id:N}.{nonce}", Cookie);
        return Response(flow);
    }

    public async Task<object> ConfirmAsync(EmailCodeRequest request)
    {
        RequestValidator.Validate(request);
        Configured();
        User user;
        EmailChallenge flow;
        Payload? payload;
        // Read once to identify the lock, then reload and validate under the per-account lock.
        var pendingUserId = (await CurrentAsync()).User.Id;
        db.ChangeTracker.Clear();
        await using (var transaction = await writeLock.AcquireAsync("email-confirm", pendingUserId.ToString(), Context.RequestAborted))
        {
            var current = await CurrentAsync();
            flow = current.Flow;
            user = current.User;
            if (flow.Purpose == "enrol") throw new ApiException(400, "Сначала укажите email.");
            flow.Attempts++;
            if (!Equal(flow.CodeHash, CodeHash(flow.Id, request.Code, current.Nonce)))
            {
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
                throw new ApiException(400, "Неверный код. После 5 ошибок потребуется начать заново.");
            }
            payload = flow.ProtectedPayload == null ? null : JsonSerializer.Deserialize<Payload>(Protector.Unprotect(flow.ProtectedPayload));
            flow.UsedAt = Now;
            if (flow.Purpose != "change-email-old")
            {
                var security = await db.AccountSecurity.FindAsync(user.Id);
                if (security == null) db.AccountSecurity.Add(security = new() { UserId = user.Id });
                if (flow.Purpose == "register")
                {
                    if (!user.RegistrationPending) throw new ApiException(409, "Регистрация уже завершена. Войдите в аккаунт.");
                    if (payload?.PasswordHash != null) user.PasswordHash = payload.PasswordHash;
                    if (payload?.Name != null) user.Name = payload.Name;
                    user.RegistrationPending = false;
                    security.Version = Guid.NewGuid();
                }
                if (flow.Purpose is "change-email-new" or "enrol-confirm")
                {
                    user.Email = await AvailableEmail(payload!.Email!, user.Id);
                    security.Version = Guid.NewGuid();
                }
                if (flow.Purpose == "change-password")
                {
                    user.PasswordHash = payload!.PasswordHash!;
                    security.Version = Guid.NewGuid();
                }
                security.VerifiedEmail = user.Email;
                if (flow.Purpose.StartsWith("change-"))
                {
                    db.AdminLogs.Add(new() { ActorId = user.Id, Action = flow.Purpose, Target = user.Id.ToString() });
                    db.Notify(user.Id, "Данные входа изменены. Сессии на других устройствах завершены.", "/profile");
                }
            }
            try { await db.SaveChangesAsync(); }
            catch (DbUpdateException) { throw new ApiException(409, "Данные изменились. Начните подтверждение заново."); }
            await transaction.CommitAsync();
        }
        if (flow.Purpose == "change-email-old")
            return await IssueAsync(user, "change-email-new", payload!.Email!, flow.ProtectedPayload, true);
        Context.Response.Cookies.Delete(CookieName, Cookie);
        await session.SignInAsync(user, emailFactor: true);
        return UserMapper.ToResponse(user, await bans.GetAsync(user));
    }
}

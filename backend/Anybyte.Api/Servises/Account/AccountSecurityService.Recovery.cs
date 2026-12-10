using Anybyte.Contracts;
using Anybyte.Exceptions;
using Anybyte.Models;
using Anybyte.Validation;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace Anybyte.Servises;

public sealed partial class AccountSecurityService
{
    private const string RecoveryCookie = "anybyte.password-recovery";
    private const string RecoveryCode = "recover-password";
    private const string RecoveryVerified = "recover-verified";
    private static ApiException InvalidRecovery() => new(400, "Код неверен или истёк. Проверьте код или запросите новый.");

    public async Task RequestRecoveryAsync(PasswordRecoveryRequest request)
    {
        RequestValidator.Validate(request);
        Configured();
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.SingleOrDefaultAsync(x => x.Email == email && !x.RegistrationPending && !x.Blocked);
        if (user != null && RealEmail(user.Email))
        {
            try
            {
                await IssueAsync(user, RecoveryCode, user.Email);
                return;
            }
            catch (ApiException ex) when (ex.Status is 429 or 503)
            {
                // The public response must not disclose whether this address has an account.
            }
        }
        var nonce = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        Context.Response.Cookies.Append(RecoveryCookie, $"{Guid.NewGuid():N}.{nonce}", Cookie);
    }

    private async Task<(EmailChallenge Flow, User User, string Nonce)> RecoveryAsync(string stage)
    {
        try
        {
            var current = await CurrentAsync(stage);
            if (current.User.RegistrationPending || current.User.Blocked || current.Flow.Email != current.User.Email)
                throw InvalidRecovery();
            return current;
        }
        catch (ApiException ex) when (ex.Status == 400)
        {
            throw InvalidRecovery();
        }
    }

    public async Task VerifyRecoveryAsync(EmailCodeRequest request)
    {
        RequestValidator.Validate(request);
        Configured();
        var userId = (await RecoveryAsync(RecoveryCode)).User.Id;
        db.ChangeTracker.Clear();
        await using var tx = await writeLock.AcquireAsync("email-confirm", userId.ToString(), Context.RequestAborted);
        var (flow, _, nonce) = await RecoveryAsync(RecoveryCode);
        if (!Equal(flow.CodeHash, CodeHash(flow.Id, request.Code, nonce)))
        {
            flow.Attempts++;
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            throw InvalidRecovery();
        }
        // Rotate the browser secret so the pre-verification cookie cannot set the password.
        var grant = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        flow.Purpose = RecoveryVerified;
        flow.BrowserHash = Hash(grant);
        flow.CodeHash = "";
        flow.ExpiresAt = Now.AddMinutes(10);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        Context.Response.Cookies.Append(RecoveryCookie, $"{flow.Id:N}.{grant}", Cookie);
    }

    public async Task CompleteRecoveryAsync(RecoveredPasswordRequest request)
    {
        RequestValidator.Validate(request);
        Configured();
        var userId = (await RecoveryAsync(RecoveryVerified)).User.Id;
        db.ChangeTracker.Clear();
        await using var tx = await writeLock.AcquireAsync("email-confirm", userId.ToString(), Context.RequestAborted);
        var (flow, user, _) = await RecoveryAsync(RecoveryVerified);
        var security = await db.AccountSecurity.FindAsync(userId);
        if (security == null) db.AccountSecurity.Add(security = new() { UserId = userId });
        security.Version = Guid.NewGuid();
        security.VerifiedEmail = user.Email;
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, request.NewPassword);
        flow.UsedAt = Now;
        db.Notify(userId, "Пароль восстановлен по почте. Предыдущие сеансы завершены.", "/profile");
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        Context.Response.Cookies.Delete(RecoveryCookie, Cookie);
        await session.SignInAsync(user, emailFactor: true);
    }
}

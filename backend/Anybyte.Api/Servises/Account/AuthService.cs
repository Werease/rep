using Anybyte.Contracts;
using Anybyte.Data;
using Anybyte.Exceptions;
using Anybyte.Interface;
using Anybyte.Mappings;
using Anybyte.Models;
using Anybyte.Validation;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

namespace Anybyte.Servises;
public sealed class AuthService(
    AppDb db,
    ISessionService session,
    IUserBanService bans,
    IAccountSecurityService security,
    IConfiguration config,
    IDatabaseLock locks) : IAuthService
{
    private bool demo => config.GetValue<bool>("Demo:Enabled");

    public async Task<object> RegisterAsync(RegisterRequest request)
    {
        RequestValidator.Validate(request);
        var email = request.Email.Trim().ToLowerInvariant();
        User user;
        var requestedHash = new PasswordHasher<User>().HashPassword(new User(), request.Password);
        await using (var transaction = await locks.AcquireAsync("registration", email))
        {
            var existing = await db.Users.SingleOrDefaultAsync(x => x.Email == email);
            if (existing != null && (!existing.RegistrationPending || !security.Enabled))
                throw new ApiException(409, "Этот email уже зарегистрирован");
            user = existing ?? new User { Email = email, Name = request.Name.Trim(), PasswordHash = requestedHash, RegistrationPending = security.Enabled };
            if (existing == null) db.Users.Add(user);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        // Repeating an unfinished registration cannot replace credentials until email ownership is proved.
        if (security.Enabled) return await security.StartRegistrationAsync(user, requestedHash, request.Name.Trim());
        await session.SignInAsync(user);
        return UserMapper.ToResponse(user);
    }

    public async Task<object> LoginAsync(LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || request.Password == null || request.Password.Length > 128)
            throw new ApiException(400, "Введите email и пароль");
        var user = await db.Users.SingleOrDefaultAsync(x => x.Email == request.Email.Trim().ToLowerInvariant());
        if (user == null || string.IsNullOrEmpty(user.PasswordHash) || new PasswordHasher<User>().VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
            throw new ApiException(401, "Неверный email или пароль");
        if (security.Enabled) return await security.StartLoginAsync(user);
        if (user.RegistrationPending) throw new ApiException(403, "Завершите подтверждение регистрации.");
        await session.SignInAsync(user);
        return UserMapper.ToResponse(user, await bans.GetAsync(user));
    }

    public async Task<UserResponse> LoginDemoAsync(string persona)
    {
        if (!demo || security.Enabled)
            throw new ApiException(404, "Не найдено");
        var email = persona switch
        {
            "seller" => "seller@anybyte.demo",
            "buyer" => "buyer@anybyte.demo",
            "admin" => "admin@anybyte.demo",
            "moderator" => "moderator@anybyte.demo",
            _ => throw new ApiException(400, "Неизвестная роль")};
        var user = await db.Users.SingleAsync(x => x.Email == email);
        await session.SignInAsync(user);
        return UserMapper.ToResponse(user, await bans.GetAsync(user));
    }

    public async Task LogoutAsync()
    {
        await security.CancelAsync();
        await session.SignOutAsync();
        return;
    }
}

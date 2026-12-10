using Anybyte.Data;
using Anybyte.Interface;
using Anybyte.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Servises;
public sealed class DatabaseInitializer(AppDb db, IConfiguration configuration, IRoleManagementLock roleLock, IUserBanService bans) : IDatabaseInitializer
{
    public async Task InitializeAsync()
    {
        var demo = configuration.GetValue<bool>("Demo:Enabled");
        await Seed.Run(db, demo);
        await bans.ExpireDueAsync();
        await using var transaction = await roleLock.AcquireAsync();
        var ownerEmail = configuration["BootstrapOwner:Email"]?.Trim().ToLowerInvariant();
        if (!string.IsNullOrWhiteSpace(ownerEmail) && !await db.Users.AnyAsync(user => user.Role == "Owner"))
        {
            var owner = await db.Users.SingleOrDefaultAsync(user => user.Email == ownerEmail);
            var previousRole = owner?.Role ?? "new-account";
            if (owner == null)
            {
                var ownerPassword = configuration["BootstrapOwner:Password"];
                if (string.IsNullOrEmpty(ownerPassword) || ownerPassword.Length < 16)
                    throw new InvalidOperationException("BootstrapOwner account not found. Specify an existing Anybyte email or a new password of at least 16 characters.");
                owner = new User { Name = "Владелец платформы", Email = ownerEmail };
                owner.PasswordHash = new PasswordHasher<User>().HashPassword(owner, ownerPassword);
                db.Users.Add(owner);
            }
            if (owner.Blocked)
                throw new InvalidOperationException("BootstrapOwner account is blocked. Unblock it before assigning ownership.");
            owner.Role = "Owner";
            db.AdminLogs.Add(new() { ActorId = Guid.Empty, Action = "bootstrap-owner", Target = owner.Id.ToString(),
                Reason = $"{previousRole} → Owner. Первоначальная настройка владельца из конфигурации сервера." });
            db.Notify(owner.Id, "Вам назначена роль владельца платформы. Войдите заново для обновления прав.", "/profile");
            await db.SaveChangesAsync();
        }
        var email = configuration["BootstrapAdmin:Email"];
        var password = configuration["BootstrapAdmin:Password"];
        if (demo || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password) || await db.Users.AnyAsync(user => user.Role == "Admin" || user.Role == "Owner"))
        {
            await transaction.CommitAsync();
            return;
        }
        if (password.Length < 16)
            throw new InvalidOperationException("Bootstrap admin password must have at least 16 characters");
        var administrator = new User
        {
            Email = email.Trim().ToLowerInvariant(),
            Name = "Администратор",
            Role = "Admin"
        };
        administrator.PasswordHash = new PasswordHasher<User>().HashPassword(administrator, password);
        db.Users.Add(administrator);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}

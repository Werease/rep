using Anybyte.Contracts;
using Anybyte.Data;
using Anybyte.Interface;
using Anybyte.Models;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Servises;

public sealed class UserBanService(AppDb db, IRoleManagementLock roleLock, TimeProvider clock) : IUserBanService
{
    public async Task<BanResponse?> GetAsync(User user)
    {
        if (!user.Blocked) return null;
        var ban = await db.UserBans.FindAsync(user.Id);
        if (ban != null) return BanResponse.From(ban.Reason, ban.StartedAt, ban.Until);
        var log = await db.AdminLogs.Where(x => x.Target == user.Id.ToString() && x.Action == "block")
            .OrderByDescending(x => x.CreatedAt).FirstOrDefaultAsync();
        return BanResponse.From(log?.Reason ?? "Аккаунт заблокирован администрацией платформы.", log?.CreatedAt, null);
    }

    public async Task ExpireDueAsync(CancellationToken ct = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var due = db.UserBans.Where(x => x.Until != null && x.Until <= now && db.Users.Any(u => u.Id == x.UserId && u.Blocked));
        if (!await due.AnyAsync(ct)) return;
        // Serialize with manual bans and owner changes, and recheck after taking the lock.
        await using var transaction = await roleLock.AcquireAsync();
        foreach (var ban in await due.AsNoTracking().ToListAsync(ct))
        {
            var changed = await db.Users.Where(x => x.Id == ban.UserId && x.Blocked)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.Blocked, false), ct);
            if (changed == 0) continue;
            db.AdminLogs.Add(new() { ActorId = Guid.Empty, Action = "expire-ban", Target = ban.UserId.ToString(),
                Reason = $"Срок блокировки истёк: {ban.Until:O}.", CreatedAt = now });
            db.Notify(ban.UserId, "Срок блокировки истёк. Доступ к аккаунту восстановлен.", "/profile");
        }
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }
}

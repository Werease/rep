using Anybyte.Data;
using Anybyte.Interface;
using Anybyte.Models;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Servises;
public sealed class ProjectViewService(AppDb db, IDatabaseLock locks, IHttpContextAccessor http, TimeProvider clock)
{
    public async Task CountAsync(Project project, Guid? viewerId)
    {
        var ct = http.HttpContext?.RequestAborted ?? default;
        var identity = viewerId is Guid id && id != Guid.Empty ? "user:" + id : "ip:" + http.HttpContext?.Connection.RemoteIpAddress;
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)));
        await using var transaction = await locks.AcquireAsync("project-view", project.Id + ":" + hash, ct);
        var now = clock.GetUtcNow().UtcDateTime;
        var seen = await db.ProjectViews.FindAsync([project.Id, hash], ct);
        if (seen != null && seen.SeenAt > now.AddMinutes(-30)) return;
        if (seen == null) db.ProjectViews.Add(new() { ProjectId = project.Id, ViewerHash = hash, SeenAt = now });
        else seen.SeenAt = now;
        await db.Projects.Where(x => x.Id == project.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.Views, x => x.Views + 1), ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        await db.Entry(project).ReloadAsync(ct);
    }
}

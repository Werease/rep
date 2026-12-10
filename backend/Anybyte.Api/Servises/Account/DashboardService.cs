using Anybyte.Data;
using Anybyte.Interface;
using Anybyte.Mappings;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Servises;
public sealed class DashboardService(
    AppDb db,
    IAccessService access,
    IProjectMapper mapper, IHttpContextAccessor http) : IDashboardService
{
    public async Task<object> GetAsync()
    {
        var user = await access.GetCurrentUserAsync();
        var ct = http.HttpContext?.RequestAborted ?? default;
        var projectPage = RequestPage.Read(http.HttpContext, "projects-");
        var auditPage = RequestPage.Read(http.HttpContext, "audits-");
        var notificationPage = RequestPage.Read(http.HttpContext, "notifications-");
        var projectsQuery = db.Projects.AsNoTracking().Where(x => x.SellerId == user.Id && !x.Deleted);
        var auditsQuery = db.Audits.AsNoTracking().Where(x => x.UserId == user.Id);
        var notificationsQuery = db.Notifications.AsNoTracking().Where(x => x.UserId == user.Id);
        var totalProjects = await projectsQuery.CountAsync(ct);
        RequestPage.Headers(http.HttpContext, projectPage, totalProjects, "projects-");
        RequestPage.Headers(http.HttpContext, auditPage, await auditsQuery.CountAsync(ct), "audits-");
        RequestPage.Headers(http.HttpContext, notificationPage, await notificationsQuery.CountAsync(ct), "notifications-");
        var projects = await projectsQuery.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id).Skip(projectPage.Offset).Take(projectPage.Size).ToListAsync(ct);
        var result = await ProjectResponses.MapAsync(db, mapper, projects, true, ct);
        var runs = await auditsQuery.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id).Skip(auditPage.Offset).Take(auditPage.Size).ToListAsync(ct);
        return new
        {
            projects = result,
            stats = new { projects = totalProjects,
                selling = await projectsQuery.CountAsync(x => x.Review == "approved" && !x.Withdrawn && !x.ModerationHidden && !x.Sold, ct),
                views = await projectsQuery.SumAsync(x => (long)x.Views, ct),
                audits = await auditsQuery.CountAsync(x => x.Status == "completed", ct) },
            audits = runs.Select(AuditMapper.ToResponse),
            notifications = await notificationsQuery.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id).Skip(notificationPage.Offset).Take(notificationPage.Size).ToListAsync(ct)
        };
    }

    public async Task<object> GetActivityAsync()
    {
        var user = await access.GetCurrentUserAsync();
        var ids = db.Conversations.Where(x => x.BuyerId == user.Id || x.SellerId == user.Id).Select(x => x.Id);
        return new
        {
            unread = await db.Messages.CountAsync(x => ids.Contains(x.ConversationId) && x.SenderId != user.Id && x.ReadAt == null),
            notifications = await db.Notifications.Where(x => x.UserId == user.Id).OrderByDescending(x => x.CreatedAt).Take(15).ToListAsync()
        };
    }

    public async Task ReadNotificationsAsync()
    {
        await db.Notifications.Where(x => x.UserId == access.UserId && !x.Read).ExecuteUpdateAsync(s => s.SetProperty(x => x.Read, true));
        return;
    }
}

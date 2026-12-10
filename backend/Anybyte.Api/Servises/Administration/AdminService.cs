using Anybyte.Contracts;
using Anybyte.Data;
using Anybyte.Exceptions;
using Anybyte.Extensions;
using Anybyte.Interface;
using Anybyte.Validation;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Servises;
public sealed class AdminService(
    AppDb db,
    IAccessService access,
    IProjectMapper mapper,
    IRoleManagementLock roleLock,
    TimeProvider clock,
    IHttpContextAccessor http) : IAdminService
{
    public async Task<AdminOverviewResponse> GetAsync()
    {
        await access.GetStaffUserAsync();
        var ct = http.HttpContext?.RequestAborted ?? default;
        var projectPage = RequestPage.Read(http.HttpContext, "projects-");
        var userPage = RequestPage.Read(http.HttpContext, "users-");
        var reportPage = RequestPage.Read(http.HttpContext, "reports-");
        var supportPage = RequestPage.Read(http.HttpContext, "support-");
        var logPage = RequestPage.Read(http.HttpContext, "logs-");
        var stats = new AdminStats(await db.Projects.CountAsync(x => !x.Deleted && x.Review == "pending", ct),
            await db.Reports.CountAsync(x => x.Status == "open", ct), await db.Conversations.CountAsync(x => x.Support && x.Status == "open", ct),
            await db.Users.CountAsync(ct), await db.Users.CountAsync(x => x.Role == "Owner" && !x.Blocked, ct));
        var projects = db.Projects.AsNoTracking().Where(x => !x.Deleted);
        if (http.HttpContext?.Request.Query["projects-review"].ToString() == "pending") projects = projects.Where(x => x.Review == "pending");
        if (!string.IsNullOrWhiteSpace(projectPage.Q)) projects = projects.Where(x => x.SearchText.Contains(projectPage.Q.ToLower())
            || db.Users.Any(u => u.Id == x.SellerId && u.Name.Contains(projectPage.Q)));
        var users = db.Users.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(userPage.Q)) users = users.Where(x => x.Email.Contains(userPage.Q) || x.Name.Contains(userPage.Q)
            || x.Role.Contains(userPage.Q) || x.GitHubLogin != null && x.GitHubLogin.Contains(userPage.Q));
        var reports = db.Reports.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(reportPage.Q)) reports = reports.Where(x => x.Reason.Contains(reportPage.Q));
        var support = db.Conversations.AsNoTracking().Where(x => x.Support);
        var logs = db.AdminLogs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(logPage.Q)) logs = logs.Where(x => x.Action.Contains(logPage.Q) || x.Reason.Contains(logPage.Q) || x.Target.Contains(logPage.Q));
        if (!string.IsNullOrWhiteSpace(supportPage.Q)) support = support.Where(x => x.Subject.Contains(supportPage.Q));
        RequestPage.Headers(http.HttpContext, projectPage, await projects.CountAsync(ct), "projects-");
        RequestPage.Headers(http.HttpContext, userPage, await users.CountAsync(ct), "users-");
        RequestPage.Headers(http.HttpContext, reportPage, await reports.CountAsync(ct), "reports-");
        RequestPage.Headers(http.HttpContext, supportPage, await support.CountAsync(ct), "support-");
        RequestPage.Headers(http.HttpContext, logPage, await logs.CountAsync(ct), "logs-");
        var projectDtos = await ProjectResponses.MapAsync(db, mapper, await projects.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id).Skip(projectPage.Offset).Take(projectPage.Size).ToListAsync(ct), true, ct);
        var userRows = await users.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id).Skip(userPage.Offset).Take(userPage.Size)
            .Select(x => new { x.Id, x.Name, x.Email, x.Role, x.Blocked, x.GitHubLogin, x.CreatedAt, x.AvatarMediaId }).ToListAsync(ct);
        var blockedIds = userRows.Where(x => x.Blocked).Select(x => x.Id).ToArray();
        var banRows = await db.UserBans.AsNoTracking().Where(x => blockedIds.Contains(x.UserId)).ToDictionaryAsync(x => x.UserId, ct);
        var userDtos = userRows.Select(x => new AdminUserResponse(x.Id, x.Name, x.Email, x.Role, x.Blocked, x.GitHubLogin, x.CreatedAt,
            !x.Blocked ? null : banRows.TryGetValue(x.Id, out var ban) ? BanResponse.From(ban.Reason, ban.StartedAt, ban.Until) : BanResponse.From("Аккаунт заблокирован администрацией платформы.", null, null), Anybyte.Mappings.UserMapper.AvatarUrl(x.AvatarMediaId))).ToArray();
        var reportDtos = await reports.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id).Skip(reportPage.Offset).Take(reportPage.Size)
            .Select(x => new AdminReportResponse(x.Id, x.ReporterId, x.ProjectId, x.MessageId, x.Reason, x.Status, x.Resolution, x.CreatedAt,
                db.Messages.Where(m => m.Id == x.MessageId).Select(m => m.Text).FirstOrDefault())).ToListAsync(ct);
        return new AdminOverviewResponse(projectDtos, userDtos, reportDtos,
            await support.OrderByDescending(x => x.UpdatedAt).ThenBy(x => x.Id).Skip(supportPage.Offset).Take(supportPage.Size)
                .Select(x => new SupportResponse(x.Id, x.BuyerId, x.Subject, x.Status, x.UpdatedAt, db.Users.Where(u => u.Id == x.BuyerId).Select(u => u.Name).FirstOrDefault())).ToListAsync(ct),
            await logs.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).Skip(logPage.Offset).Take(logPage.Size)
                .Select(x => new AdminLogResponse(x.Id, x.ActorId, x.Action, x.Target, x.Reason, x.CreatedAt, db.Users.Where(u => u.Id == x.ActorId).Select(u => u.Name).FirstOrDefault())).ToListAsync(ct), stats);
    }

    public async Task ReviewProjectAsync(Guid id, ReviewRequest request)
    {
        var user = await access.GetStaffUserAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var project = await db.Projects.FindAsync(id) ?? throw new ApiException(404, "Проект не найден");
        if (request.Action is "reject" or "hide" or "delete" && string.IsNullOrWhiteSpace(request.Reason))
            throw new ApiException(400, "Укажите причину");
        switch (request.Action)
        {
            case "approve":
                if (request.ExpectedUpdatedAt == null || project.Review != "pending" || project.Source == "none" || !project.RightsConfirmed)
                    throw new ApiException(409, "Обновите очередь и проверьте актуальную версию проекта");
                var approved = await db.Projects.Where(x => x.Id == id && x.Review == "pending" && x.UpdatedAt == request.ExpectedUpdatedAt && x.RightsConfirmed && x.Source != "none" && !x.Deleted).ExecuteUpdateAsync(s => s.SetProperty(x => x.Review, "approved").SetProperty(x => x.ModerationHidden, false).SetProperty(x => x.Version, Guid.NewGuid()).SetProperty(x => x.ReviewReason, (string? )null));
                if (approved == 0)
                    throw new ApiException(409, "Проект изменился после открытия очереди. Проверьте новую версию.");
                await db.Entry(project).ReloadAsync();
                break;
            case "reject":
                project.Review = "rejected";
                project.ReviewReason = request.Reason;
                break;
            case "hide":
                project.ModerationHidden = true;
                project.ReviewReason = request.Reason;
                break;
            case "delete":
                if (!user.Administrator())
                    throw new ApiException(403, "Удаление доступно администратору");
                project.Deleted = true;
                if (project.ArchivePath != null)
                {
                    db.FileDeletions.Add(new() { Path = project.ArchivePath, ProjectId = project.Id });
                    project.ArchivePath = null;
                }

                break;
            default:
                throw new ApiException(400, "Неизвестное действие");
        }

        db.AdminLogs.Add(new() { ActorId = user.Id, Action = request.Action, Target = id.ToString(), Reason = request.Reason ?? "" });
        db.Notify(project.SellerId, $"Модерация «{project.Title}»: {request.Action switch {"approve" => "одобрено", "reject" => "отклонено", "hide" => "скрыто", _ => "удалено"}}. {request.Reason}");
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return;
    }

    public async Task SetUserBlockAsync(Guid id, UserBlockRequest request)
    {
        RequestValidator.Validate(request);
        var reason = request.Reason.Trim();
        if (reason.Length < 3)
            throw new ApiException(400, "Укажите причину: не менее 3 символов.");
        if (request.Blocked == false && request.DurationMinutes != null)
            throw new ApiException(400, "При разблокировке срок указывать не нужно.");
        var actor = await access.GetAdministratorAsync();
        await using var transaction = await roleLock.AcquireAsync();
        await db.Entry(actor).ReloadAsync();
        if (actor.Blocked || !actor.Administrator())
            throw new ApiException(403, "Права администратора изменились. Войдите заново.");
        var user = await db.Users.FindAsync(id) ?? throw new ApiException(404, "Пользователь не найден");
        if (user.Blocked != request.ExpectedBlocked || user.Blocked == request.Blocked)
            throw new ApiException(409, "Статус блокировки изменился. Обновите список пользователей.");
        if (actor.Id == id)
            throw new ApiException(400, "Нельзя заблокировать собственный аккаунт");
        if (actor.Role != "Owner" && user.Role is "Owner" or "Admin")
            throw new ApiException(400, "Блокировка администраторов и владельцев доступна только владельцу платформы");
        if (user.Role == "Owner" && !user.Blocked)
            await EnsureOtherOwnerAsync(user.Id);
        user.Blocked = request.Blocked!.Value;
        var now = clock.GetUtcNow().UtcDateTime;
        DateTime? until = user.Blocked && request.DurationMinutes is int minutes ? now.AddMinutes(minutes) : null;
        if (user.Blocked)
        {
            var ban = await db.UserBans.FindAsync(id);
            if (ban == null) { ban = new() { UserId = id }; db.UserBans.Add(ban); }
            ban.Reason = reason;
            ban.StartedAt = now;
            ban.Until = until;
        }
        db.AdminLogs.Add(new() { ActorId = actor.Id, Action = user.Blocked ? "block" : "unblock", Target = id.ToString(),
            Reason = reason + (user.Blocked ? until is null ? " Срок: бессрочно." : $" До {until:O}." : ""), CreatedAt = now });
        db.Notify(id, user.Blocked ? "Аккаунт заблокирован. Причина и срок доступны после входа." : "Блокировка снята. Доступ к аккаунту восстановлен.", "/profile");
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return;
    }

    public Task ChangeUserRoleAsync(Guid id, UserRoleRequest request)
    {
        RequestValidator.Validate(request);
        return ChangeRoleAsync(id, request.Role, request.ExpectedRole, request.Reason, false);
    }

    public Task ChangePlatformRoleAsync(Guid id, PlatformRoleRequest request)
    {
        RequestValidator.Validate(request);
        return ChangeRoleAsync(id, request.Role, request.ExpectedRole, request.Reason, true);
    }

    private async Task ChangeRoleAsync(Guid id, string role, string expectedRole, string suppliedReason, bool ownerOnly)
    {
        var actor = await access.GetAdministratorAsync();
        var reason = suppliedReason.Trim();
        if (reason.Length < 3)
            throw new ApiException(400, "Укажите причину изменения роли: не менее 3 символов.");

        await using var transaction = await roleLock.AcquireAsync();
        await db.Entry(actor).ReloadAsync();
        if (actor.Blocked || !actor.Administrator() || ownerOnly && actor.Role != "Owner")
            throw new ApiException(403, "Для этого изменения нужна актуальная роль владельца платформы.");
        var user = await db.Users.FindAsync(id) ?? throw new ApiException(404, "Пользователь не найден");
        if (!ownerOnly && (actor.Id == id || user.Role is "Admin" or "Owner"))
            throw new ApiException(400, "Через управление модераторами нельзя изменять роли администраторов и владельцев.");
        if (user.Role != expectedRole || user.Role == role)
            throw new ApiException(409, "Роль пользователя уже изменилась. Обновите список пользователей.");
        if (role != "User" && user.Blocked)
            throw new ApiException(409, "Сначала разблокируйте пользователя, затем назначьте служебную роль.");
        if (user.Role == "Owner" && !user.Blocked)
            await EnsureOtherOwnerAsync(user.Id);

        var updated = await db.Users.Where(x => x.Id == id && x.Role == expectedRole && (role == "User" || !x.Blocked))
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.Role, role));
        if (updated == 0)
            throw new ApiException(409, "Пользователь изменился. Обновите список и повторите действие.");

        db.AdminLogs.Add(new()
        {
            ActorId = actor.Id,
            Action = (expectedRole, role) switch
            {
                (_, "Owner") => "grant-owner", ("Owner", _) => "revoke-owner",
                (_, "Admin") => "grant-admin", ("Admin", _) => "revoke-admin",
                (_, "Moderator") => "grant-moderator", _ => "revoke-moderator"
            },
            Target = id.ToString(),
            Reason = $"{expectedRole} → {role}. {reason}"
        });
        db.Notify(id, (role switch { "Owner" => "Вам назначена роль владельца платформы. ", "Admin" => "Вам назначена роль администратора. ", "Moderator" => "Вам назначена роль модератора. ", _ => "Вам установлена роль участника. " })
            + "Войдите в аккаунт заново для обновления прав. Причина: " + reason, "/profile");
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private async Task EnsureOtherOwnerAsync(Guid excludedId)
    {
        if (!await db.Users.AnyAsync(x => x.Id != excludedId && x.Role == "Owner" && !x.Blocked))
            throw new ApiException(409, "Нельзя снять роль или заблокировать последнего активного владельца платформы. Сначала назначьте другого владельца.");
    }

    public async Task ResolveReportAsync(Guid id, ReasonRequest request)
    {
        RequestValidator.Validate(request);
        var user = await access.GetStaffUserAsync();
        var report = await db.Reports.FindAsync(id) ?? throw new ApiException(404, "Жалоба не найдена");
        report.Status = "resolved";
        report.Resolution = request.Reason;
        db.AdminLogs.Add(new() { ActorId = user.Id, Action = "resolve-report", Target = id.ToString(), Reason = request.Reason });
        db.Notify(report.ReporterId, "Жалоба рассмотрена: " + request.Reason);
        await db.SaveChangesAsync();
        return;
    }

    public async Task CloseSupportAsync(Guid id)
    {
        var user = await access.GetStaffUserAsync();
        var chat = await db.Conversations.FindAsync(id);
        if (chat == null || !chat.Support)
            throw new ApiException(404, "Обращение не найдено");
        chat.Status = "closed";
        db.AdminLogs.Add(new() { ActorId = user.Id, Action = "close-support", Target = id.ToString() });
        db.Notify(chat.BuyerId, "Обращение в поддержку закрыто", "/messages/" + id);
        await db.SaveChangesAsync();
        return;
    }
}

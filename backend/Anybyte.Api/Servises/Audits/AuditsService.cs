using Anybyte.Contracts;
using Anybyte.Data;
using Anybyte.Exceptions;
using Anybyte.Interface;
using Anybyte.Mappings;
using Anybyte.Models;
using Anybyte.Serialization;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Servises;
public sealed class AuditsService(AppDb db, IAccessService access, IConfiguration config, IDatabaseLock locks) : IAuditsService
{
    public async Task<AuditQueuedResponse> QueueAsync(Guid id, AuditRequest request)
    {
        var user = await access.GetCurrentUserAsync();
        await using var transaction = await locks.AcquireAsync("project-source", "queue");
        var project = await access.GetOwnedProjectAsync(id, user);
        if (project.Source == "none")
            throw new ApiException(400, "Сначала добавьте исходники");
        if (request.AiConsent && (!request.SourceCodeConsent || request.AiProvider != Anybyte.Configuration.AiAuditOptions.SupportedProvider))
            throw new ApiException(400, "Для ИИ-ревью нужно согласие на передачу исходного кода Selectel Token Factory. Обновите страницу и подтвердите согласие.");
        if (request.AiConsent && !(config.GetSection("AI").Get<Anybyte.Configuration.AiAuditOptions>() ?? new()).IsConfigured)
            throw new ApiException(503, "Настройте провайдера Selectel, API-ключ Token Factory и идентификатор модели на сервере.");
        if (await db.Audits.AnyAsync(x => x.ProjectId == id && (x.Status == "queued" || x.Status == "running")))
            throw new ApiException(409, "Аудит уже выполняется");
        if (await db.Audits.CountAsync(x => x.UserId == user.Id && x.CreatedAt > DateTime.UtcNow.AddDays(-1)) >= 10)
            throw new ApiException(429, "Лимит: 10 аудитов в сутки");
        var run = new AuditRun
        {
            ProjectId = id,
            UserId = user.Id,
            AiConsent = request.AiConsent && request.SourceCodeConsent,
            ResultJson = request.AiConsent && request.SourceCodeConsent
                ? DataJson.Encode(new AuditCodeConsent(AuditCodeConsent.CurrentScope, DateTime.UtcNow, project.CommitSha, project.ArchivePath)) : null
        };
        db.Audits.Add(run);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return new AuditQueuedResponse(run.Id, run.Status);
    }

    public async Task<AuditResponse> GetAsync(Guid id)
    {
        var run = await db.Audits.FindAsync(id);
        if (run == null || run.UserId != access.UserId)
            throw new ApiException(404, "Отчёт не найден");
        return AuditMapper.ToResponse(run);
    }
}

using Anybyte.Contracts;
using Anybyte.Data;
using Anybyte.Exceptions;
using Anybyte.Interface;
using Anybyte.Serialization;
using Microsoft.EntityFrameworkCore;
using Anybyte.Configuration;
using System.Text.Json;

namespace Anybyte.Servises;
public sealed class AuditProcessingService(
    AppDb db,
    IRepositoryService repos,
    IConfiguration config,
    ICodeAuditService codeAudit) : IAuditProcessingService
{
    public async Task ProcessNextAsync(CancellationToken ct)
    {
        var settings = config.GetSection("AI").Get<AiAuditOptions>() ?? new();
        var stale = DateTime.UtcNow.AddSeconds(-settings.LeaseSeconds);
        var run = await db.Audits.Where(x => x.Status == "queued" || (x.Status == "running" && x.StartedAt < stale)).OrderBy(x => x.CreatedAt).FirstOrDefaultAsync(ct);
        if (run == null)
            return;
        if (run.Attempts >= 3)
        {
            await db.Audits.Where(x => x.Id == run.Id && (x.Status == "queued" || x.Status == "running" && x.StartedAt < stale))
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, "failed").SetProperty(x => x.Error, "Превышено число попыток. Запустите аудит заново."), ct);
            return;
        }

        var started = DateTime.UtcNow;
        var claimed = await db.Audits.Where(x => x.Id == run.Id && (x.Status == "queued" || (x.Status == "running" && x.StartedAt < stale))).ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, "running").SetProperty(x => x.StartedAt, started).SetProperty(x => x.Attempts, x => x.Attempts + 1), ct);
        if (claimed == 0)
            return;
        await db.Entry(run).ReloadAsync(ct);
        // Use the persisted precision for the lease token (PostgreSQL truncates sub-microsecond ticks).
        started = run.StartedAt!.Value;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(settings.JobBudgetSeconds));
        try
        {
            var project = await db.Projects.FindAsync([run.ProjectId], ct) ?? throw new ApiException(404, "Проект удалён");
            var user = await db.Users.FindAsync([run.UserId], ct) ?? throw new ApiException(404, "Пользователь удалён");
            if (user.Blocked || project.Deleted)
                throw new ApiException(403, "Аудит недоступен");
            object result;
            if (project.Source == "demo")
            {
                await Task.Delay(1500, timeout.Token);
                result = AuditReportFactory.CreateDemo(project);
            }
            else
            {
                byte[] zip = project.Source == "zip" ? await File.ReadAllBytesAsync(project.ArchivePath!, timeout.Token) : await repos.Snapshot(project, user, timeout.Token);
                var f = RepositoryInspector.Inspect(zip);
                project.StackJson = DataJson.Encode(f.Stack);
                if (project.Source == "zip")
                    project.LanguagesJson = DataJson.Encode(RepositoryInspector.Percent(f.LanguageBytes));
                var score = 35 + (f.Documentation ? 15 : 0) + (f.Tests ? 20 : 0) + (f.Lockfile ? 10 : 0) + (f.Launch ? 10 : 0) + (f.License ? 10 : 0);
                project.AuditScore = score;
                project.AuditSummary = $"Статически: {f.Files} файлов · {(f.Tests ? "есть признаки тестов" : "тесты не найдены")} · {(f.Documentation ? "есть README" : "нет README")}";
                var facts = new[]
                {
                    $"Рассмотрено файлов: {f.Files}; объём: {f.Bytes} байт.",
                    f.Documentation ? "README найден." : "README не найден.",
                    f.Tests ? "Найдены имена файлов тестов; тесты не запускались." : "Файлы с признаками тестов не найдены.",
                    f.Lockfile ? "Найден lock-файл зависимостей." : "Lock-файл не найден.",
                    f.License ? "Найден файл лицензии; условия не интерпретировались." : "Файл лицензии не найден.",
                    f.Launch ? "Найдена конфигурация запуска; запуск не проверен." : "Типовая конфигурация запуска не найдена."
                };
                var risks = new List<string>
                {
                    "Известные уязвимости и актуальность версий не проверены по внешней базе.",
                    "Качество архитектуры, работоспособность и права продавца не подтверждены."
                };
                if (f.SecretFiles)
                    risks.Add("Найдены имена потенциально чувствительных файлов. Содержимое не выводится; проверьте секреты и отзовите скомпрометированные ключи.");
                CodeAuditResult? ai = null;
                var aiOptions = config.GetSection("AI").Get<AiAuditOptions>() ?? new();
                var consent = DataJson.Decode<AuditCodeConsent?>(run.ResultJson, null);
                if (run.AiConsent && consent?.Scope != AuditCodeConsent.CurrentScope)
                    risks.Add("Согласие для текущего провайдера Selectel не получено. Код не отправлялся; запустите ИИ-аудит заново с новым согласием.");
                if (run.AiConsent && consent?.Scope == AuditCodeConsent.CurrentScope)
                {
                    if (consent.CommitSha != project.CommitSha || consent.ArchivePath != project.ArchivePath)
                        throw new ApiException(409, "Источник изменился после согласия. Запустите аудит заново.");
                    ai = await codeAudit.AnalyzeAsync(RepositoryCodeReader.Read(zip, aiOptions), f, timeout.Token);
                    if (ai.CompletedBatches > 0)
                        project.AuditSummary = $"ИИ-ревью кода: {ai.Findings.Length} замечаний для проверки, рассмотрено файлов: {ai.ReviewedFiles}. Балл — статические признаки комплектации.";
                }
                result = new
                {
                    mode = ai?.CompletedBatches > 0 ? "ai-code" : "static",
                    score,
                    scoreKind = "completeness",
                    confidence = ai?.CompletedBatches > 0 ? "ИИ-гипотезы; ссылки на код сверены, выводы требуют проверки человеком" : "Низкая: только статические признаки",
                    coverage = ai?.CompletedBatches > 0
                        ? $"ИИ-ревью: файлов — {ai.ReviewedFiles}, символов — {ai.ReviewedCharacters}; пакеты: {ai.CompletedBatches}/{ai.TotalBatches}. Код не выполнялся."
                        : "Метаданные и структура файлов; код не выполнялся",
                    date = DateTime.UtcNow,
                    commitSha = project.CommitSha,
                    codeConsent = consent?.Scope == AuditCodeConsent.CurrentScope ? new { scope = consent.Scope, grantedAt = consent.GrantedAt } : null,
                    facts,
                    strengths = facts.Where(x => x.Contains("найден", StringComparison.OrdinalIgnoreCase) && !x.Contains("не найден")).ToArray(),
                    risks,
                    recommendations = new[]
                    {
                        "Проверить сборку и тесты в изолированной среде.",
                        "Проверить лицензии зависимостей и цепочку прав.",
                        "Обновить зависимости после проверки совместимости.",
                        "Уточнить состав активов, затраты и подтверждение спроса."
                    },
                    effort = "Не определён: нужна проверка сценариев продукта и ручное ревью.",
                    valuation = new
                    {
                        low = (int? )null,
                        high = (int? )null,
                        explanation = "Недостаточно данных для обоснованного ценового диапазона. Цена продавца не является оценкой аудита."
                    },
                    profitability = "Нет данных о выручке, расходах и спросе. Реальную рентабельность определить невозможно.",
                    monetization = new[]
                    {
                        "Гипотеза: подписка на размещённую версию продукта.",
                        "Гипотеза: лицензирование исходного кода или заказная доработка. Спрос требует проверки."
                    },
                    ai = ai == null ? (JsonElement?)null : JsonSerializer.SerializeToElement(ai, new JsonSerializerOptions(JsonSerializerDefaults.Web))
                };
            }

            // The configured lease always exceeds the whole job budget, including source download.
            project.AuditAt = DateTime.UtcNow;
            if (project.Source == "demo")
                project.AuditScore ??= 82;
            run.Status = "completed";
            run.CompletedAt = DateTime.UtcNow;
            run.ResultJson = DataJson.Encode(result);
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            var completed = await db.Audits.Where(x => x.Id == run.Id && x.Status == "running" && x.StartedAt == started)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, "completed").SetProperty(x => x.CompletedAt, run.CompletedAt)
                    .SetProperty(x => x.ResultJson, run.ResultJson), ct);
            if (completed == 0) { db.ChangeTracker.Clear(); return; }
            db.Entry(run).State = EntityState.Unchanged;
            db.Notify(user.Id, $"Аудит «{project.Title}» завершён", "/dashboard?tab=audits");
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (Exception e)when (!ct.IsCancellationRequested)
        {
            // Discard ALL tracked project changes, including a score computed before a failure.
            var runId = run.Id;
            db.ChangeTracker.Clear();
            run = await db.Audits.SingleAsync(x => x.Id == runId, ct);
            if (run.Status != "running" || run.StartedAt != started) return;
            var error = e is ApiException ? e.Message : "Не удалось завершить анализ. Проверьте доступ и лимиты репозитория.";
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            if (await db.Audits.Where(x => x.Id == runId && x.Status == "running" && x.StartedAt == started)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, "failed").SetProperty(x => x.CompletedAt, DateTime.UtcNow)
                    .SetProperty(x => x.Error, error), ct) == 0) return;
            db.Notify(run.UserId, "Аудит не завершён. Подробности в кабинете.");
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
    }
}

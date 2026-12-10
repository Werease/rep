using Anybyte.Contracts;
using Anybyte.Data;
using Anybyte.Exceptions;
using Anybyte.Extensions;
using Anybyte.Interface;
using Anybyte.Mappings;
using Anybyte.Serialization;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Servises;
public sealed class ProjectSourcesService(
    AppDb db,
    IAccessService access,
    IProjectMapper mapper,
    IProjectAssetService assets,
    IRepositoryService repos,
    IConfiguration config,
    IDatabaseLock locks, string? uploadRoot = null) : IProjectSourcesService
{
    private bool demo => config.GetValue<bool>("Demo:Enabled");

    public async Task<ProjectResponse> ConnectRepositoryAsync(
        Guid id,
        RepoRequest request,
        CancellationToken cancellationToken)
    {
        var user = await access.GetCurrentUserAsync();
        var project = await access.GetOwnedProjectAsync(id, user);
        await assets.EnsureSourceEditableAsync(project);
        await repos.Connect(project, user, request.Repository, cancellationToken);
        await using var transaction = await locks.AcquireAsync("project-source", "queue", cancellationToken);
        await assets.EnsureSourceEditableAsync(project);
        if (project.ArchivePath != null)
        {
            db.FileDeletions.Add(new() { Path = project.ArchivePath, ProjectId = project.Id });
            project.ArchivePath = null;
        }

        project.Review = "draft";
        project.AuditScore = null;
        project.AuditAt = null;
        project.AuditSummary = "Аудит ещё не проводился";
        await db.SaveChangesAsync();
        await transaction.CommitAsync(cancellationToken);
        return mapper.ToResponse(project, UserMapper.ToPublicResponse(user), true);
    }

    public async Task<ProjectResponse> ConnectDemoAsync(Guid id)
    {
        if (!demo)
            throw new ApiException(404, "Не найдено");
        var user = await access.GetCurrentUserAsync();
        await using var transaction = await locks.AcquireAsync("project-source", "queue");
        var project = await access.GetOwnedProjectAsync(id, user);
        await assets.EnsureSourceEditableAsync(project);
        project.Source = "demo";
        if (project.ArchivePath != null)
            db.FileDeletions.Add(new() { Path = project.ArchivePath, ProjectId = project.Id });
        project.ArchivePath = null;
        project.Repository = null;
        project.PrivateRepository = true;
        project.CommitSha = null;
        project.Review = "draft";
        project.StackJson = DataJson.Encode(new[] { "React", "ASP.NET Core", "PostgreSQL" });
        project.LanguagesJson = DataJson.Encode(new Dictionary<string, decimal> { { "TypeScript", 65 }, { "C#", 25 }, { "CSS", 10 } });
        project.AuditSummary = "Демонстрационный источник; аудит не выполнялся";
        project.AuditScore = null;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return mapper.ToResponse(project, UserMapper.ToPublicResponse(user), true);
    }

    public async Task<ProjectResponse> UploadArchiveAsync(
        Guid id,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        var user = await access.GetCurrentUserAsync();
        var project = await access.GetOwnedProjectAsync(id, user);
        await assets.EnsureSourceEditableAsync(project);
        if (!file.FileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) || file.Length > 20 * 1024 * 1024 || file.Length == 0)
            throw new ApiException(400, "Принимается ZIP до 20 МБ");
        await using var stream = file.OpenReadStream();
        var data = await RepositoryInspector.ReadLimited(stream, 20 * 1024 * 1024, cancellationToken);
        RepoFacts facts;
        try
        {
            facts = RepositoryInspector.Inspect(data);
        }
        catch (InvalidDataException)
        {
            throw new ApiException(400, "Некорректный ZIP");
        }

        var path = Path.GetFullPath(Path.Combine(uploadRoot ?? "App_Data/uploads", Guid.NewGuid() + ".zip"));
        await File.WriteAllBytesAsync(path, data, cancellationToken);
        // If the transaction fails, the unreferenced new file is reclaimed by FileCleanupWorker.
        await using var transaction = await locks.AcquireAsync("project-source", "queue", cancellationToken);
        await assets.EnsureSourceEditableAsync(project);
        if (project.ArchivePath != null)
            db.FileDeletions.Add(new() { Path = project.ArchivePath, ProjectId = project.Id });
        project.ArchivePath = path;
        project.Source = "zip";
        project.Repository = null;
        project.PrivateRepository = true;
        project.CommitSha = null;
        project.Review = "draft";
        project.AuditScore = null;
        project.AuditAt = null;
        project.AuditSummary = "Аудит ещё не проводился";
        project.LanguagesJson = DataJson.Encode(RepositoryInspector.Percent(facts.LanguageBytes));
        project.StackJson = DataJson.Encode(facts.Stack);
        project.CodeUpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await transaction.CommitAsync(cancellationToken);
        return mapper.ToResponse(project, UserMapper.ToPublicResponse(user), true);
    }

    public async Task<FileDownload> DownloadArchiveAsync(Guid id)
    {
        var user = await access.GetCurrentUserAsync();
        var project = await db.Projects.FindAsync(id);
        if (project == null || project.ArchivePath == null || user.Id != project.SellerId && !user.Staff())
            throw new ApiException(404, "Файл не найден");
        return new FileDownload(project.ArchivePath, "application/zip", "project.zip");
    }
}

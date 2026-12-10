using Anybyte.Data;
using Anybyte.Exceptions;
using Anybyte.Interface;
using Anybyte.Models;
using Anybyte.Serialization;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Servises;
public sealed class ProjectAssetService(AppDb db) : IProjectAssetService
{
    public async Task VerifyMediaAsync(Project project, User user)
    {
        var allowed = new[]
        {
            "orbit",
            "formly",
            "neuro",
            "flow",
            "shop",
            "commit",
            "pulse",
            "wander"
        };
        var urls = DataJson.Decode(project.ScreenshotsJson, Array.Empty<string>()).ToList();
        if (!allowed.Contains(project.Cover))
            urls.Add(project.Cover);
        foreach (var url in urls)
        {
            if (!url.StartsWith("/media/") || !Guid.TryParse(url[7..], out var id) || !await db.Media.AnyAsync(x => x.Id == id && x.OwnerId == user.Id))
                throw new ApiException(400, "Используйте собственные загруженные изображения");
        }
    }

    public async Task EnsureSourceEditableAsync(Project project)
    {
        project.UpdatedAt = DateTime.UtcNow;
        if (project.Sold)
            throw new ApiException(409, "У проданного проекта нельзя менять исходники");
        if (await db.Audits.AnyAsync(x => x.ProjectId == project.Id && (x.Status == "queued" || x.Status == "running")))
            throw new ApiException(409, "Дождитесь завершения аудита перед заменой исходников");
    }
}

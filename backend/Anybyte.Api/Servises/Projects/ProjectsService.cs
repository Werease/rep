using Anybyte.Contracts;
using Anybyte.Data;
using Anybyte.Exceptions;
using Anybyte.Extensions;
using Anybyte.Interface;
using Anybyte.Mappings;
using Anybyte.Models;
using Anybyte.Validation;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Servises;
public sealed class ProjectsService(
    AppDb db,
    IAccessService access,
    IProjectMapper mapper,
    IProjectAssetService assets,
    ProjectViewService views) : IProjectsService
{
    public async Task<ProjectResponse> GetAsync(Guid id)
    {
        var project = await db.Projects.FindAsync(id);
        var user = await db.Users.FindAsync(access.UserId);
        var seller = project == null ? null : await db.Users.FindAsync(project.SellerId);
        if (project == null || project.Deleted || seller?.Blocked == true && user?.Staff() != true || project.Status is not ("selling" or "sold") && user?.Id != project.SellerId && user?.Staff() != true)
            throw new ApiException(404, "Проект не найден");
        if (user?.Id != project.SellerId)
        {
            await views.CountAsync(project, user?.Id);
        }

        return mapper.ToResponse(project, seller == null ? null : UserMapper.ToPublicResponse(seller), user?.Id == project.SellerId || user?.Staff() == true);
    }

    public async Task<ProjectResponse> CreateAsync(ListingRequest request)
    {
        var user = await access.GetCurrentUserAsync();
        if (user.GitHubId == null && !user.DemoGitHub)
            throw new ApiException(403, "Для продажи привяжите GitHub в профиле");
        var project = new Project
        {
            SellerId = user.Id,
            Source = "none"
        };
        ProjectRules.Apply(project, request);
        await assets.VerifyMediaAsync(project, user);
        db.Projects.Add(project);
        await db.SaveChangesAsync();
        return mapper.ToResponse(project, UserMapper.ToPublicResponse(user), true);
    }

    public async Task<ProjectResponse> UpdateAsync(Guid id, ListingRequest request)
    {
        var user = await access.GetCurrentUserAsync();
        var project = await access.GetOwnedProjectAsync(id, user);
        if (project.Sold)
            throw new ApiException(409, "Проданный проект нельзя редактировать");
        ProjectRules.Apply(project, request);
        await assets.VerifyMediaAsync(project, user);
        project.Review = "draft";
        project.ReviewReason = null;
        await db.SaveChangesAsync();
        return mapper.ToResponse(project, UserMapper.ToPublicResponse(user), true);
    }

    public async Task SubmitAsync(Guid id)
    {
        var user = await access.GetCurrentUserAsync();
        var project = await access.GetOwnedProjectAsync(id, user);
        if (project.Source == "none" || !project.RightsConfirmed || user.GitHubId == null && !user.DemoGitHub)
            throw new ApiException(400, "Подключите репозиторий или ZIP, привяжите GitHub и подтвердите права");
        if (project.Sold)
            throw new ApiException(409, "Проект уже продан");
        project.Review = "pending";
        project.ReviewReason = null;
        project.Withdrawn = false;
        db.Notify(user.Id, $"«{project.Title}» отправлен на ручную модерацию");
        await db.SaveChangesAsync();
        return;
    }

    public async Task<object> ChangeStateAsync(Guid id, string action)
    {
        var user = await access.GetCurrentUserAsync();
        var project = await access.GetOwnedProjectAsync(id, user);
        switch (action)
        {
            case "hide":
                project.Withdrawn = true;
                break;
            case "resume":
                if (project.ModerationHidden)
                    throw new ApiException(409, "Объявление скрыто модерацией. Исправьте его и отправьте на повторную проверку.");
                if (project.Sold)
                    throw new ApiException(409, "Проданный проект нельзя вернуть в продажу");
                project.Withdrawn = false;
                break;
            case "sold":
                project.Sold = true;
                break;
            default:
                throw new ApiException(400, "Неизвестное действие");
        }

        await db.SaveChangesAsync();
        return new
        {
            status = project.Status
        };
    }
}

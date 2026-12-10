using Anybyte.Contracts;
using Anybyte.Data;
using Anybyte.Interface;
using Anybyte.Mappings;
using Anybyte.Models;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Servises;
public static class ProjectResponses
{
    public static async Task<ProjectResponse[]> MapAsync(AppDb db, IProjectMapper mapper, IReadOnlyCollection<Project> projects, bool owner = false, CancellationToken ct = default)
    {
        var ids = projects.Select(x => x.SellerId).Distinct().ToArray();
        var sellers = await db.Users.AsNoTracking().Where(x => ids.Contains(x.Id))
            .Select(x => new PublicUserResponse(x.Id, x.Name, x.Bio, x.Contacts, x.GitHubLogin, x.CreatedAt, UserMapper.AvatarUrl(x.AvatarMediaId))).ToDictionaryAsync(x => x.Id, ct);
        return projects.Select(x => mapper.ToResponse(x, sellers.GetValueOrDefault(x.SellerId), owner)).ToArray();
    }
}

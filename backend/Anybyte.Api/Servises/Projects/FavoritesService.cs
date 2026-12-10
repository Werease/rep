using Anybyte.Data;
using Anybyte.Exceptions;
using Anybyte.Interface;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Servises;
public sealed class FavoritesService(AppDb db, IAccessService access) : IFavoritesService
{
    public async Task<object> GetAsync()
    {
        return await db.Favorites.Where(x => x.UserId == access.UserId).Select(x => x.ProjectId).ToListAsync();
    }

    public async Task<object> ToggleAsync(Guid id)
    {
        var user = await access.GetCurrentUserAsync();
        var project = await db.Projects.FindAsync(id);
        if (project == null || project.Deleted || project.Status != "selling")
            throw new ApiException(404, "Проект недоступен");
        var f = await db.Favorites.FindAsync(user.Id, id);
        if (f == null)
            db.Favorites.Add(new() { UserId = user.Id, ProjectId = id });
        else
            db.Favorites.Remove(f);
        await db.SaveChangesAsync();
        return new
        {
            favorite = f == null
        };
    }
}

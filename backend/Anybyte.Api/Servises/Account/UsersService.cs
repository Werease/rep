using Anybyte.Data;
using Anybyte.Exceptions;
using Anybyte.Interface;
using Anybyte.Mappings;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Servises;
public sealed class UsersService(AppDb db, IAccessService access) : IUsersService
{
    public async Task<object?> GetAsync(Guid id)
    {
        var user = await db.Users.FindAsync(id);
        return user == null || user.Blocked || user.RegistrationPending ? null : UserMapper.ToPublicResponse(user);
    }

    public async Task<object> ToggleBlockAsync(Guid id)
    {
        var user = await access.GetCurrentUserAsync();
        if (id == user.Id || !await db.Users.AnyAsync(x => x.Id == id))
            throw new ApiException(400, "Недопустимый пользователь");
        var block = await db.Blocks.FindAsync(user.Id, id);
        if (block == null)
            db.Blocks.Add(new() { UserId = user.Id, BlockedId = id });
        else
            db.Blocks.Remove(block);
        await db.SaveChangesAsync();
        return new
        {
            blocked = block == null
        };
    }
}

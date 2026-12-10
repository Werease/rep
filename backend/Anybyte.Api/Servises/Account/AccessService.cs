using Anybyte.Data;
using Anybyte.Exceptions;
using Anybyte.Extensions;
using Anybyte.Interface;
using Anybyte.Models;
using Anybyte.Validation;
namespace Anybyte.Servises;
public sealed class AccessService(AppDb db, IHttpContextAccessor http) : IAccessService
{
    public Guid UserId => http.HttpContext?.User.Id() ?? Guid.Empty;

    public async Task<User> GetCurrentUserAsync()
    {
        var user = await db.Users.FindAsync(UserId) ?? throw new ApiException(401, "Войдите в аккаунт");
        if (user.Blocked) throw new ApiException(403, "Аккаунт заблокирован");
        return user;
    }
    public async Task<User> GetStaffUserAsync()
    {
        var user = await GetCurrentUserAsync();
        if (!user.Staff())
            throw new ApiException(403, "Недостаточно прав");
        return user;
    }

    public async Task<User> GetAdministratorAsync()
    {
        var user = await GetCurrentUserAsync();
        if (!user.Administrator())
            throw new ApiException(403, "Требуется администратор");
        return user;
    }

    public async Task<Project> GetOwnedProjectAsync(Guid id, User user)
    {
        var project = await db.Projects.FindAsync(id);
        if (project == null || project.Deleted)
            throw new ApiException(404, "Проект не найден");
        if (project.SellerId != user.Id)
            throw new ApiException(403, "Доступ только владельцу");
        return project;
    }

    public async Task<Conversation> GetConversationAsync(Guid id, User user)
    {
        var conversation = await db.Conversations.FindAsync(id);
        if (conversation == null || !ConversationAccessRules.Participant(conversation, user))
            throw new ApiException(404, "Диалог не найден");
        return conversation;
    }
}

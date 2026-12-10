using Anybyte.Models;
namespace Anybyte.Interface;
public interface IAccessService
{
    Guid UserId { get; }

    Task<User> GetCurrentUserAsync();
    Task<User> GetStaffUserAsync();
    Task<User> GetAdministratorAsync();
    Task<Project> GetOwnedProjectAsync(Guid id, User user);
    Task<Conversation> GetConversationAsync(Guid id, User user);
}

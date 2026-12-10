using Anybyte.Contracts;
using Anybyte.Models;
namespace Anybyte.Mappings;
public static class UserMapper
{
    public static string? AvatarUrl(Guid? mediaId) => mediaId is {} id ? "/media/" + id : null;
    public static PublicUserResponse ToPublicResponse(User user) => new(user.Id, user.Name, user.Bio, user.Contacts, user.GitHubLogin, user.CreatedAt, AvatarUrl(user.AvatarMediaId));
    public static UserResponse ToResponse(User user, BanResponse? ban = null) => new(user.Id, user.Name, user.Email, user.Bio, user.Contacts, user.Role, user.GitHubLogin, user.GitHubId != null || user.DemoGitHub, user.DemoGitHub, user.Blocked, ban, user.PasswordHash.Length > 0, AvatarUrl(user.AvatarMediaId));
}

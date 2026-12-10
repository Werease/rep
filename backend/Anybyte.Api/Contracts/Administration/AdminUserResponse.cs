namespace Anybyte.Contracts;
public sealed record AdminUserResponse(Guid Id, string Name, string Email, string Role, bool Blocked, string? GitHubLogin, DateTime CreatedAt, BanResponse? Ban, string? AvatarUrl = null);

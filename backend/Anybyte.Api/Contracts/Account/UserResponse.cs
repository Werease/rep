namespace Anybyte.Contracts;
public record UserResponse(
    Guid Id,
    string Name,
    string Email,
    string Bio,
    string Contacts,
    string Role,
    [property: System.Text.Json.Serialization.JsonPropertyName("githubLogin")] string? GitHubLogin,
    bool GithubLinked,
    bool DemoGitHub,
    bool Blocked,
    BanResponse? Ban,
    bool HasPassword = true,
    string? AvatarUrl = null);

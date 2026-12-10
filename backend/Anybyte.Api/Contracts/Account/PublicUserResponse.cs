namespace Anybyte.Contracts;
public record PublicUserResponse(
    Guid Id,
    string Name,
    string Bio,
    string Contacts,
    [property: System.Text.Json.Serialization.JsonPropertyName("githubLogin")] string? GitHubLogin,
    DateTime CreatedAt,
    string? AvatarUrl = null);

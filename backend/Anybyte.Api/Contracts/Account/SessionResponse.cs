namespace Anybyte.Contracts;
public record SessionResponse(
    UserResponse? User,
    string? Csrf,
    bool Demo,
    bool GithubConfigured,
    bool AiConfigured,
    bool EmailSecurityEnabled = false);

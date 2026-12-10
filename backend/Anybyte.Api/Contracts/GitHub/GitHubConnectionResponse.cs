namespace Anybyte.Contracts;

public record GitHubConnectionResponse(
    bool Configured, bool Linked, bool Demo, string? Login,
    string? InstallationUrl, bool CanDisconnect);

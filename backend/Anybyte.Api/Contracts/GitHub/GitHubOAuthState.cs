namespace Anybyte.Contracts;

public sealed record GitHubOAuthState(string State, Guid UserId, string Verifier, DateTimeOffset ExpiresAt);

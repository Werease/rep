namespace Anybyte.Contracts;

// This server-only contract must never be returned by a controller.
public sealed record GitHubToken(
    string AccessToken, string? RefreshToken = null,
    DateTimeOffset? ExpiresAt = null, DateTimeOffset? RefreshExpiresAt = null);

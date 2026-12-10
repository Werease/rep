using Anybyte.Contracts;
using Anybyte.Models;
namespace Anybyte.Interface;

public interface IGitHubTokenService
{
    string Protect(GitHubToken token);
    Task<GitHubToken> ExchangeCodeAsync(string code, string verifier, CancellationToken ct);
    Task<string> GetAccessTokenAsync(User user, CancellationToken ct);
}

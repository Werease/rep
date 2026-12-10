using Anybyte.Contracts;
namespace Anybyte.Interface;
public interface IGitHubService
{
    string GetAuthorizationUrl();
    Task<string> CompleteAuthorizationAsync(CancellationToken ct);
    string GetFailureUrl(string message);
    Task<GitHubConnectionResponse> GetConnectionAsync();
    Task<IReadOnlyList<GitHubRepositoryResponse>> GetRepositoriesAsync(CancellationToken ct);
    Task DisconnectAsync();
    Task LinkDemoAsync();
}

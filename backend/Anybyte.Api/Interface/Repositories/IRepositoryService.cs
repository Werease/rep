using Anybyte.Models;
using System.Text.Json;

namespace Anybyte.Interface;
public interface IRepositoryService
{
    Task<HttpClient> CreateClientAsync(User user, CancellationToken ct = default);
    Task<JsonElement> Get(
        HttpClient http,
        string path,
        CancellationToken ct = default);
    Task Connect(
        Project project,
        User user,
        string input,
        CancellationToken ct);
    Task<byte[]> Snapshot(
        Project project,
        User user,
        CancellationToken ct);
}

using Anybyte.Exceptions;
using Anybyte.Interface;
using Anybyte.Models;
using Anybyte.Serialization;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Anybyte.Servises;
public class RepositoryService(IHttpClientFactory factory, IGitHubTokenService tokens) : IRepositoryService
{
    public async Task<HttpClient> CreateClientAsync(User user, CancellationToken ct = default)
    {
        var token = await tokens.GetAccessTokenAsync(user, ct);
        var http = factory.CreateClient("github");
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return http;
    }

    public static string Normalize(string input)
    {
        input = input.Trim().Replace("https://github.com/", "").TrimEnd('/');
        if (!Regex.IsMatch(input, @"^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$") || input.Split('/').Any(x => x is "." or ".."))
            throw new ApiException(400, "Укажите owner/repository или ссылку github.com");
        return input;
    }

    public async Task<JsonElement> Get(
        HttpClient http,
        string path,
        CancellationToken ct = default)
    {
        try
        {
            using var response = await http.GetAsync("https://api.github.com/" + path, ct);
            EnsureSuccess(response);
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            return json.RootElement.Clone();
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException || ex is OperationCanceledException && !ct.IsCancellationRequested)
        {
            throw new ApiException(502, "Не удалось получить данные GitHub. Повторите попытку позже.");
        }
    }

    private static void EnsureSuccess(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode) return;
        throw new ApiException((int)response.StatusCode switch { 401 => 409, 403 => 403, 404 => 404, 429 => 429, _ => 502 },
            (int)response.StatusCode switch
            {
                401 => "Доступ GitHub отозван или истёк. Обновите привязку в профиле.",
                403 or 429 => "GitHub ограничил запрос: проверьте разрешения приложения и лимит API.",
                404 => "Репозиторий недоступен. Установите GitHub App на этот репозиторий и проверьте права доступа.",
                _ => "GitHub временно недоступен. Повторите попытку позже."
            });
    }

    public async Task Connect(
        Project project,
        User user,
        string input,
        CancellationToken ct)
    {
        if (user.GitHubId == null || user.ProtectedToken == null)
            throw new ApiException(400, "Для настоящего репозитория привяжите GitHub");
        var repo = Normalize(input);
        using var http = await CreateClientAsync(user, ct);
        var data = await Get(http, $"repos/{repo}", ct);
        if (!GitHubService.CanSell(data))
            throw new ApiException(403, "Нужен доступ владельца или разработчика к репозиторию");
        var branch = data.GetProperty("default_branch").GetString()!;
        var commit = await Get(http, $"repos/{repo}/commits/{Uri.EscapeDataString(branch)}", ct);
        project.Repository = repo;
        project.PrivateRepository = data.GetProperty("private").GetBoolean();
        project.Source = "github";
        project.CommitSha = commit.GetProperty("sha").GetString();
        project.CodeUpdatedAt = data.GetProperty("pushed_at").GetDateTime().ToUniversalTime();
        var langs = await Get(http, $"repos/{repo}/languages", ct);
        var bytes = langs.EnumerateObject().ToDictionary(x => x.Name, x => x.Value.GetInt64());
        project.LanguagesJson = DataJson.Encode(RepositoryInspector.Percent(bytes));
        var zip = await Snapshot(project, user, ct);
        project.StackJson = DataJson.Encode(RepositoryInspector.Inspect(zip).Stack);
    }

    public async Task<byte[]> Snapshot(
        Project project,
        User user,
        CancellationToken ct)
    {
        using var http = await CreateClientAsync(user, ct);
        // Re-check access immediately before reading the immutable snapshot.
        await Get(http, $"repos/{Normalize(project.Repository!)}", ct);
        if (project.CommitSha == null || !Regex.IsMatch(project.CommitSha, "^[a-f0-9]{40}$"))
            throw new ApiException(400, "Нет зафиксированного commit SHA");
        using var response = await http.GetAsync($"https://api.github.com/repos/{project.Repository}/zipball/{project.CommitSha}", HttpCompletionOption.ResponseHeadersRead, ct);
        EnsureSuccess(response);
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        return await RepositoryInspector.ReadLimited(stream, 20 * 1024 * 1024, ct);
    }
}

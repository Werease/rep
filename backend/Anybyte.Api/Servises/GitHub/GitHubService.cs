using Anybyte.Contracts;
using Anybyte.Data;
using Anybyte.Exceptions;
using Anybyte.Interface;
using Anybyte.Models;
using Anybyte.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Anybyte.Servises;

public sealed class GitHubService(
    AppDb db, IAccessService access, ISessionService session,
    IRepositoryService repos, IGitHubTokenService tokens, IConfiguration config, IAccountSecurityService security,
    IDataProtectionProvider dp, IOptions<GitHubOptions> options,
    IHttpClientFactory factory, IWebHostEnvironment environment,
    IHttpContextAccessor accessor) : IGitHubService
{
    private const string StateCookie = "anybyte.github.state";
    private GitHubOptions Settings => options.Value;
    private HttpContext Context => accessor.HttpContext ?? throw new InvalidOperationException("HTTP request is unavailable");
    private CookieOptions Cookie => new() { Path = "/api/github", HttpOnly = true,
        SameSite = SameSiteMode.Lax, Secure = !environment.IsDevelopment(), MaxAge = TimeSpan.FromMinutes(10) };

    public string GetAuthorizationUrl()
    {
        if (!Settings.IsConfigured)
            throw new ApiException(503, "Сначала настройте Client ID и Client Secret GitHub App на сервере.");
        var state = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var verifier = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var value = dp.CreateProtector("github-state-v2").Protect(JsonSerializer.Serialize(
            new GitHubOAuthState(state, access.UserId, verifier, DateTimeOffset.UtcNow.AddMinutes(10))));
        Context.Response.Cookies.Append(StateCookie, value, Cookie);
        Context.Response.Headers.CacheControl = "no-store";
        return QueryHelpers.AddQueryString("https://github.com/login/oauth/authorize", new Dictionary<string, string?>
        {
            ["client_id"] = Settings.ClientId, ["redirect_uri"] = Settings.CallbackUrl,
            ["state"] = state, ["code_challenge"] = WebEncoders.Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier))),
            ["code_challenge_method"] = "S256", ["prompt"] = "select_account"
        });
    }

    public async Task<string> CompleteAuthorizationAsync(CancellationToken ct)
    {
        Context.Response.Headers.CacheControl = "no-store";
        var cookie = Context.Request.Cookies[StateCookie];
        Context.Response.Cookies.Delete(StateCookie, Cookie);
        if (cookie == null)
            throw new ApiException(400, "Сессия подключения истекла. Начните привязку GitHub заново.");
        GitHubOAuthState state;
        try
        {
            state = JsonSerializer.Deserialize<GitHubOAuthState>(dp.CreateProtector("github-state-v2").Unprotect(cookie))!;
        }
        catch (Exception ex) when (ex is CryptographicException or JsonException)
        {
            throw new ApiException(400, "Не удалось проверить сессию GitHub. Начните привязку заново.");
        }
        if (state == null || state.State != Context.Request.Query["state"] || state.ExpiresAt < DateTimeOffset.UtcNow)
            throw new ApiException(400, "Проверка OAuth state не пройдена. Начните привязку заново.");
        // Reject changing the Anybyte account in a second tab while OAuth is in progress.
        if (state.UserId != access.UserId)
            throw new ApiException(403, "Аккаунт Anybyte изменился во время подключения. Начните привязку заново.");
        if (Context.Request.Query.ContainsKey("error"))
            throw new ApiException(400, "Вы отменили доступ к GitHub. Подключение можно повторить в любое время.");
        var code = Context.Request.Query["code"].ToString();
        if (code.Length is 0 or > 1000)
            throw new ApiException(400, "GitHub не вернул код авторизации.");
        var token = await tokens.ExchangeCodeAsync(code, state.Verifier, ct);
        using var http = factory.CreateClient("github");
        http.DefaultRequestHeaders.Authorization = new("Bearer", token.AccessToken);
        var github = await repos.Get(http, "user", ct);
        var gid = github.GetProperty("id").ToString();
        var login = github.GetProperty("login").GetString()!;
        var linked = await db.Users.SingleOrDefaultAsync(x => x.GitHubId == gid, ct);
        User user;
        if (state.UserId != Guid.Empty)
        {
            user = await db.Users.FindAsync(state.UserId) ?? throw new ApiException(401, "Войдите в аккаунт");
            if (linked != null && linked.Id != user.Id)
                throw new ApiException(409, "Этот GitHub уже связан с другим аккаунтом Anybyte.");
            if (user.GitHubId != null && user.GitHubId != gid)
                throw new ApiException(409, "Выберите уже привязанный GitHub. Для смены сначала отключите его в профиле.");
        }
        else
        {
            user = linked ?? new User { Name = login, Email = $"github-{gid}@users.anybyte.local" };
            if (linked == null)
            {
                if (github.TryGetProperty("name", out var name) && name.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(name.GetString()))
                    user.Name = name.GetString()![..Math.Min(name.GetString()!.Length, 100)];
                db.Users.Add(user);
            }
        }
        if (user.Blocked)
        {
            if (user.GitHubId != gid)
                throw new ApiException(403, "Во время блокировки нельзя привязывать GitHub.");
            if (state.UserId == Guid.Empty && security.Enabled && security.RequireGitHubCode)
            {
                await security.StartLoginAsync(user);
                return config["App:Origin"]!.TrimEnd('/') + "/auth/email";
            }
            await session.SignInAsync(user, method: "github");
            return config["App:Origin"]!.TrimEnd('/') + "/profile";
        }
        user.GitHubId = gid;
        user.GitHubLogin = login;
        user.ProtectedToken = tokens.Protect(token);
        user.DemoGitHub = false;
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException) { throw new ApiException(409, "Привязка изменилась. Повторите вход через GitHub."); }
        if (state.UserId == Guid.Empty && security.Enabled && security.RequireGitHubCode)
        {
            await security.StartLoginAsync(user);
            return config["App:Origin"]!.TrimEnd('/') + "/auth/email";
        }
        await session.SignInAsync(user, method: "github");
        return config["App:Origin"]!.TrimEnd('/') + "/profile?github=connected";
    }

    public string GetFailureUrl(string message) => config["App:Origin"]!.TrimEnd('/')
        + "/github/result?error=" + Uri.EscapeDataString(message);

    public async Task<GitHubConnectionResponse> GetConnectionAsync()
    {
        var user = await access.GetCurrentUserAsync();
        return new(Settings.IsConfigured, user.GitHubId != null || user.DemoGitHub,
            user.DemoGitHub, user.GitHubLogin, Settings.InstallationUrl, !string.IsNullOrEmpty(user.PasswordHash));
    }

    public async Task<IReadOnlyList<GitHubRepositoryResponse>> GetRepositoriesAsync(CancellationToken ct)
    {
        var user = await access.GetCurrentUserAsync();
        using var http = await repos.CreateClientAsync(user, ct);
        var result = new Dictionary<string, GitHubRepositoryResponse>(StringComparer.OrdinalIgnoreCase);
        // Bound work and fail explicitly rather than silently omitting later pages.
        for (var page = 1; page <= 10; page++)
        {
            var data = await repos.Get(http, $"user/installations?per_page=100&page={page}", ct);
            var installations = data.GetProperty("installations");
            foreach (var installation in installations.EnumerateArray())
            {
                var id = installation.GetProperty("id").GetInt64();
                for (var repoPage = 1; repoPage <= 100; repoPage++)
                {
                    var reposData = await repos.Get(http, $"user/installations/{id}/repositories?per_page=100&page={repoPage}", ct);
                    var list = reposData.GetProperty("repositories");
                    foreach (var repo in list.EnumerateArray())
                    {
                        if (!CanSell(repo)) continue;
                        var name = repo.GetProperty("full_name").GetString()!;
                        result[name] = new(name, repo.GetProperty("private").GetBoolean());
                    }
                    if (list.GetArrayLength() < 100) break;
                    if (repoPage == 100) throw new ApiException(422, "Слишком много репозиториев. Укажите нужный репозиторий вручную.");
                }
            }
            if (installations.GetArrayLength() < 100) break;
            if (page == 10) throw new ApiException(422, "Слишком много установок GitHub App. Укажите репозиторий вручную.");
        }
        return result.Values.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    internal static bool CanSell(JsonElement repo) => repo.TryGetProperty("permissions", out var permissions)
        && (permissions.TryGetProperty("push", out var push) && push.ValueKind == JsonValueKind.True
            || permissions.TryGetProperty("admin", out var admin) && admin.ValueKind == JsonValueKind.True);

    public async Task DisconnectAsync()
    {
        var user = await access.GetCurrentUserAsync();
        if (string.IsNullOrEmpty(user.PasswordHash))
            throw new ApiException(409, "GitHub — единственный способ входа в аккаунт. Отключение недоступно.");
        user.GitHubId = null;
        user.GitHubLogin = null;
        user.ProtectedToken = null;
        user.DemoGitHub = false;
        await db.SaveChangesAsync();
    }

    public async Task LinkDemoAsync()
    {
        if (!config.GetValue<bool>("Demo:Enabled")) throw new ApiException(404, "Не найдено");
        var user = await access.GetCurrentUserAsync();
        if (user.GitHubId == null) { user.DemoGitHub = true; user.GitHubLogin = "demo-developer"; }
        await db.SaveChangesAsync();
    }
}

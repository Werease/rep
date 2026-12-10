using Microsoft.AspNetCore.WebUtilities;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.Json;

namespace Anybyte.GitHub.Tests;

// Only outbound GitHub HTTP is replaced. Browser HTTP, controllers, cookies, EF and services are real.
public sealed class FakeGitHub : HttpMessageHandler, IHttpClientFactory
{
    public FakeAiProvider Ai { get; } = new();
    public long UserId { get; set; } = 123;
    public string Login { get; set; } = "test-seller";
    public string? ExpectedChallenge { get; set; }
    public bool PkceVerified { get; private set; }
    public bool ExpiredResponse { get; set; }
    public bool FailToken { get; set; }
    public string TokenError { get; set; } = "bad_verification_code";
    public HttpStatusCode TokenErrorStatus { get; set; } = HttpStatusCode.OK;
    public HttpStatusCode? ApiError { get; set; }
    public int RefreshCalls { get; private set; }
    public int SecondPageCalls { get; private set; }
    public bool AllowPush { get; set; } = true;
    public TimeSpan RepositoryListDelay { get; set; }
    public const string Sha = "0123456789abcdef0123456789abcdef01234567";

    public HttpClient CreateClient(string name)
    {
        if (name == "ai-audit") return Ai.CreateClient(name);
        var http = new HttpClient(this, disposeHandler: false);
        http.DefaultRequestHeaders.UserAgent.ParseAdd("Anybyte-GitHub-Tests/1.0");
        http.DefaultRequestHeaders.Accept.ParseAdd(name == "github-oauth" ? "application/json" : "application/vnd.github+json");
        return http;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        if (request.RequestUri!.Host == "github.com")
        {
            var form = QueryHelpers.ParseQuery(await request.Content!.ReadAsStringAsync(ct));
            if (form["client_id"] != "test-client" || form["client_secret"] != "test-secret")
                throw new InvalidOperationException("OAuth credentials were not sent to GitHub");
            var refreshing = form.TryGetValue("grant_type", out var grant) && grant == "refresh_token";
            if (refreshing)
            {
                RefreshCalls++;
                if (form["refresh_token"] != "ghr_test") throw new InvalidOperationException("Wrong refresh token");
            }
            else
            {
                var verifier = form["code_verifier"].ToString();
                var challenge = WebEncoders.Base64UrlEncode(System.Security.Cryptography.SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
                PkceVerified = verifier.Length >= 43 && challenge == ExpectedChallenge;
                if (!PkceVerified) throw new InvalidOperationException("PKCE verifier does not match the challenge");
            }
            if (FailToken)
            {
                var error = Json(new { error = TokenError, error_description = "SECRET_PROVIDER_DETAIL" });
                error.StatusCode = TokenErrorStatus;
                return error;
            }
            return Json(new { access_token = "ghu_test", refresh_token = "ghr_test",
                expires_in = ExpiredResponse && !refreshing ? -10 : 28800,
                refresh_token_expires_in = 15897600, token_type = "bearer" });
        }
        if (request.RequestUri.Host != "api.github.com") throw new InvalidOperationException("Unexpected outbound host");
        if (request.Headers.Authorization?.Parameter is not ("ghu_test" or "legacy-token"))
            throw new InvalidOperationException("Missing server-side access token");
        if (ApiError != null) return new(ApiError.Value) { Content = new StringContent("{}") };
        var path = request.RequestUri.AbsolutePath;
        if (path == "/user") return Json(new { id = UserId, login = Login, name = "Тестовый разработчик" });
        if (path == "/user/installations")
        {
            if (RepositoryListDelay > TimeSpan.Zero)
            {
                Console.WriteLine("UI fixture: repository list request in progress (simulated GitHub delay).");
                await Task.Delay(RepositoryListDelay, ct);
            }
            return Json(new { installations = new[] { new { id = 77 } } });
        }
        object Repo(string name, bool push = true) => new { full_name = name, @private = true, permissions = new { push, admin = false } };
        if (path == "/user/installations/77/repositories")
        {
            var page = QueryHelpers.ParseQuery(request.RequestUri.Query)["page"];
            if (page == "1") return Json(new { repositories = Enumerable.Range(0, 100).Select(i => Repo("test/repo-" + i)) });
            SecondPageCalls++;
            return Json(new { repositories = new[] { Repo("test/private-project"), Repo("test/read-only", false) } });
        }
        if (path == "/repos/test/private-project") return Json(new { @private = true,
            default_branch = "main", pushed_at = "2026-10-01T10:00:00Z", permissions = new { push = AllowPush, admin = false } });
        if (path == "/repos/test/private-project/commits/main") return Json(new { sha = Sha });
        if (path == "/repos/test/private-project/languages") return Json(new { TypeScript = 900, CSS = 100 });
        if (path == "/repos/test/private-project/zipball/" + Sha)
        {
            using var buffer = new MemoryStream();
            using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, true))
            {
                using var writer = new StreamWriter(zip.CreateEntry("snapshot/package.json").Open());
                writer.Write("{\"dependencies\":{\"react\":\"19.0.0\"}}");
            }
            return new(HttpStatusCode.OK) { Content = new ByteArrayContent(buffer.ToArray()) };
        }
        throw new InvalidOperationException("Unexpected GitHub endpoint: " + path);
    }

    private static HttpResponseMessage Json(object value) => new(HttpStatusCode.OK)
    { Content = new StringContent(JsonSerializer.Serialize(value), Encoding.UTF8, "application/json") };
}

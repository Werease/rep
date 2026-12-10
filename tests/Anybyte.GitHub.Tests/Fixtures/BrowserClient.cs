using Microsoft.AspNetCore.WebUtilities;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Anybyte.GitHub.Tests;

public sealed class BrowserClient : IDisposable
{
    private readonly HttpClient http;
    public CookieContainer Cookies { get; } = new();
    private string csrf = "";
    public BrowserClient(string origin) => http = new(new HttpClientHandler { AllowAutoRedirect = false,
        UseProxy = false, CookieContainer = Cookies }) { BaseAddress = new Uri(origin) };

    public async Task<JsonElement> Json(string path, HttpMethod? method = null, object? body = null, int expected = 200)
    {
        using var request = new HttpRequestMessage(method ?? HttpMethod.Get, path);
        request.Headers.Add("X-CSRF-TOKEN", csrf);
        if (body != null) request.Content = JsonContent.Create(body);
        using var response = await http.SendAsync(request);
        var content = await response.Content.ReadAsStringAsync();
        if ((int)response.StatusCode != expected) throw new Exception($"{path}: {(int)response.StatusCode}, expected {expected}: {content}");
        return content.Length == 0 ? default : JsonDocument.Parse(content).RootElement.Clone();
    }

    public async Task<JsonElement> Session()
    {
        var session = await Json("/api/session");
        csrf = session.GetProperty("csrf").GetString()!;
        return session;
    }

    public async Task<int> Status(string path, HttpMethod method, object body)
    {
        using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", csrf);
        using var response = await http.SendAsync(request);
        return (int)response.StatusCode;
    }

    public async Task Register(string name)
    {
        await Session();
        await Json("/api/auth/register", HttpMethod.Post, new { email = name + "@example.test", name,
            password = "TestPassword2026!" });
        await Session();
    }

    public async Task<Uri> Redirect(string path)
    {
        using var response = await http.GetAsync(path);
        if (response.StatusCode != HttpStatusCode.Redirect) throw new Exception($"Expected redirect for {path}: {await response.Content.ReadAsStringAsync()}");
        return response.Headers.Location!;
    }

    public async Task<string> Begin(FakeGitHub github)
    {
        var redirect = await Redirect("/api/github/start");
        if (redirect.Host != "github.com") throw new Exception("Authorization did not redirect to GitHub");
        var query = QueryHelpers.ParseQuery(redirect.Query);
        if (query["code_challenge_method"] != "S256") throw new Exception("Missing PKCE S256");
        github.ExpectedChallenge = query["code_challenge"];
        return query["state"].ToString();
    }

    public Task<Uri> Callback(string state, string suffix = "&code=test-code") => Redirect("/api/github/callback?state=" + Uri.EscapeDataString(state) + suffix);
    public void Dispose() => http.Dispose();
}

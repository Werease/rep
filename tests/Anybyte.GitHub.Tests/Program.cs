using Anybyte.Configuration;ю
using Anybyte.Contracts;
using Anybyte.Controllers;
using Anybyte.Data;
using Anybyte.Extensions;
using Anybyte.GitHub.Tests;
using Anybyte.Interface;
using Anybyte.Hubs;
using Anybyte.Middleware;
using Anybyte.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Hosting;
using System.Net;
using System.Text.Json;

if (args.Contains("--probe-selectel"))
{
    await SelectelProbe.RunAsync(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../")), args.Contains("--large-sample"), args.Contains("--representative-sample"));
    return;
}

if (args.Contains("--preview-email"))
{
    EmailTemplateChecks.Run((condition, name) => { if (!condition) throw new Exception(name); Console.WriteLine("PASS: " + name); });
    EmailTemplateChecks.WritePreviews(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../")));
    return;
}

var passed = 0;
void Check(bool condition, string name)
{
    if (!condition) throw new Exception("FAIL: " + name);
    Console.WriteLine("PASS: " + name);
    passed++;
}
string? Error(Uri uri) => QueryHelpers.ParseQuery(uri.Query)["error"];

await RequestCancellationChecks.RunAsync(Check);
SmtpFailureChecks.Run(Check);
EmailTemplateChecks.Run(Check);
await TrustedProxyChecks.RunAsync(Check);
await OwnerRoleChecks.CheckBootstrapAsync(Check);

var serveUi = args.Contains("--serve-ui");
var repositoryRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../"));
var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development",
    ContentRootPath = Path.Combine(repositoryRoot, "backend/Anybyte.Api") });
builder.WebHost.UseUrls(serveUi ? "http://127.0.0.1:5092" : "http://127.0.0.1:0");
builder.Logging.ClearProviders();
var database = $"Data Source=github-tests-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
await using var keepAlive = new SqliteConnection(database);
await keepAlive.OpenAsync();
var postgresTest = args.Contains("--postgres-test");
if (postgresTest)
{
    // Dedicated local fixture cluster only: never read application connection strings or credentials.
    var name = "anybyte_test_" + Guid.NewGuid().ToString("N");
    await using var connection = new Npgsql.NpgsqlConnection("Host=127.0.0.1;Port=55439;Database=postgres;Username=fixture;Pooling=false");
    await connection.OpenAsync();
    await using var command = new Npgsql.NpgsqlCommand("CREATE DATABASE \"" + name + "\" TEMPLATE template0 LOCALE_PROVIDER builtin BUILTIN_LOCALE 'C.UTF-8'", connection);
    await command.ExecuteNonQueryAsync();
    database = $"Host=127.0.0.1;Port=55439;Database={name};Username=fixture";
    Console.WriteLine("Temporary PostgreSQL fixture: " + name);
}
builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
{
    ["Demo:Enabled"] = "false", ["Database:Provider"] = postgresTest ? "Postgres" : "Sqlite", ["ConnectionStrings:Default"] = database,
    ["GitHub:ClientId"] = "test-client", ["GitHub:ClientSecret"] = "test-secret",
    ["GitHub:CallbackUrl"] = "http://localhost:5080/api/github/callback", ["GitHub:AppSlug"] = "anybyte-test"
});
builder.Services.AddAnybyte(builder.Configuration, builder.Environment);
// The fixture must never scan uploads belonging to a real local application.
var cleanupWorker = builder.Services.Single(x => x.ServiceType == typeof(IHostedService)
    && x.ImplementationType == typeof(Anybyte.BackgroundServices.FileCleanupWorker));
builder.Services.Remove(cleanupWorker);
var testClock = new BanChecks.TestClock();
builder.Services.AddSingleton<TimeProvider>(testClock);
if (serveUi && args.Contains("--audit-ui"))
{
    builder.Configuration["AI:Provider"] = "Selectel";
    builder.Configuration["AI:Enabled"] = "true";
    builder.Configuration["AI:ApiKey"] = "selectel-fixture-key-without-sk-prefix";
    builder.Configuration["AI:Model"] = "qwen3.8-27b";
}
builder.Services.AddControllers().AddApplicationPart(typeof(GitHubController).Assembly);
var github = new FakeGitHub();
if (serveUi && args.Contains("--timeout-ai")) github.Ai.Mode = "timeout";
if (serveUi && args.Contains("--slow-github")) github.RepositoryListDelay = TimeSpan.FromSeconds(5);
builder.Services.AddSingleton<IHttpClientFactory>(github);
builder.Services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());
var mail = new FakeEmailSender { PrintFixtureCodes = serveUi && args.Contains("--email-ui") };
builder.Services.AddSingleton<IEmailSender>(mail);
if (serveUi && args.Contains("--email-ui"))
{
    builder.Configuration["Email:Enabled"] = "true";
    builder.Configuration["Email:Password"] = "fixture-only";
}
await using var app = builder.Build();
app.UseMiddleware<ApiExceptionMiddleware>();
app.Use(async (context, next) =>
{
    try { await next(context); }
    catch (Exception ex) when (ex is not Anybyte.Exceptions.ApiException
        && ex is not Microsoft.AspNetCore.Antiforgery.AntiforgeryValidationException
        && !(ex is OperationCanceledException && context.RequestAborted.IsCancellationRequested))
    { Console.Error.WriteLine(ex); throw; }
});
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRouting();
// Separate test partitions keep this suite focused on OAuth semantics, not request-rate limits.
var requestNumber = 1;
app.Use((context, next) => { context.Connection.RemoteIpAddress = new IPAddress(Interlocked.Increment(ref requestNumber)); return next(context); });
app.UseRateLimiter();
app.UseMiddleware<BanExpiryMiddleware>();
app.UseAuthentication();
app.UseMiddleware<AccountBanMiddleware>();
app.UseAuthorization();
app.UseMiddleware<CsrfMiddleware>();
app.MapControllers();
app.MapHub<ChatHub>("/hubs/chat");
app.MapFallbackToController("{*path:nonfile}", "Index", "Spa");
await using (var scope = app.Services.CreateAsyncScope())
{
    await DatabaseMigrations.ApplyAsync(scope.ServiceProvider.GetRequiredService<AppDb>());
    if (postgresTest) await BackendHardeningChecks.PostgreSqlLegacyAsync(scope.ServiceProvider.GetRequiredService<AppDb>(), Check);
}
await app.StartAsync();
var origin = app.Urls.Single();
builder.Configuration["App:Origin"] = origin;
var options = app.Services.GetRequiredService<IOptions<GitHubOptions>>().Value;
var dp = app.Services.GetRequiredService<IDataProtectionProvider>();
await AdminRoleChecks.SeedAsync(app.Services);
await OwnerRoleChecks.SeedAsync(app.Services);
if (serveUi)
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDb>();
    var fixtureUser = new User { Name = "Тест GitHub", Email = "github-ui@example.test", GitHubId = "123",
        GitHubLogin = "test-seller", ProtectedToken = scope.ServiceProvider.GetRequiredService<IGitHubTokenService>().Protect(new GitHubToken("ghu_test")) };
    fixtureUser.PasswordHash = new PasswordHasher<User>().HashPassword(fixtureUser, "GithubUiFixture2026!");
    db.Users.Add(fixtureUser);
    if (args.Contains("--ban-ui"))
    {
        fixtureUser.Blocked = true;
        db.UserBans.Add(new() { UserId = fixtureUser.Id, Reason = "Повторное размещение объявлений с недостоверными сведениями о правах на исходный код.", StartedAt = DateTime.UtcNow, Until = DateTime.UtcNow.AddDays(7) });
    }
    await db.SaveChangesAsync();
    if (args.Contains("--paging-ui"))
    {
        var participant = new User { Email = "paging-participant@example.test", Name = "Собеседник для проверки" };
        db.Users.Add(participant);
        var projects = Enumerable.Range(1, 55).Select(i => new Project { SellerId = fixtureUser.Id, Title = $"Проверка страниц {i:00}",
            Tagline = "Демонстрационные данные проверки", Description = "Только тестовая база", Price = i * 1000, Review = "approved", Source = "demo", Featured = i <= 3 }).ToArray();
        db.Projects.AddRange(projects);
        var chat = new Conversation { SellerId = fixtureUser.Id, BuyerId = participant.Id, ProjectId = projects[0].Id, Subject = "Проверка истории сообщений" };
        db.Conversations.Add(chat);
        db.Messages.AddRange(Enumerable.Range(1, 65).Select(i => new Message { ConversationId = chat.Id, SenderId = participant.Id,
            Text = $"Сообщение {i:00} для проверки истории", CreatedAt = DateTime.UtcNow.AddMinutes(i - 70) }));
        db.Users.AddRange(Enumerable.Range(1, 55).Select(i => new User { Name = $"Участник {i:00}", Email = $"paging-{i}@example.test" }));
        await db.SaveChangesAsync();
    }
    string? auditFixturePath = null;
    if (args.Contains("--audit-ui"))
    {
        auditFixturePath = Path.Combine(Path.GetTempPath(), "anybyte-code-audit-ui-" + Guid.NewGuid().ToString("N") + ".zip");
        await File.WriteAllBytesAsync(auditFixturePath, CodeAuditChecks.Fixture);
        db.Projects.Add(new Project { SellerId = fixtureUser.Id, Title = "Тест аудита · синтетический провайдер", Tagline = "Тестовое ревью кода без вызова настоящей модели", Description = "Тестовая среда в памяти", Price = 10000,
            Source = "zip", ArchivePath = auditFixturePath, PrivateRepository = true });
        await db.SaveChangesAsync();
    }
    Console.WriteLine("GitHub UI fixture: " + origin + " — in-memory database and simulated GitHub HTTP; no real credentials.");
    try { await app.WaitForShutdownAsync(); }
    finally { if (auditFixturePath != null) File.Delete(auditFixturePath); }
    return;
}
try
{
    using var seller = new BrowserClient(origin);
    using var other = new BrowserClient(origin);
    using var guest = new BrowserClient(origin);
    await seller.Register("seller");
    await other.Register("other");
    Check((await seller.Session()).GetProperty("githubConfigured").GetBoolean(), "Complete GitHub configuration enables OAuth");
    options.ClientSecret = "";
    Check(!(await seller.Session()).GetProperty("githubConfigured").GetBoolean(), "Client ID alone does not enable OAuth");
    Check(!string.IsNullOrEmpty(Error(await seller.Redirect("/api/github/start"))), "Missing configuration redirects to a readable error");
    options.ClientSecret = "test-secret";
    var connection = await seller.Json("/api/github/connection");
    Check(!connection.GetProperty("linked").GetBoolean() && connection.GetProperty("installationUrl").GetString() == "https://github.com/apps/anybyte-test/installations/new", "Unlinked profile exposes only safe connection settings");
    await guest.Json("/api/github/connection", expected: 401);
    Check(true, "Connection settings require authentication");

    var state = await seller.Begin(github);
    Check(state.Length >= 43, "OAuth sends random state and S256 challenge");
    var redirect = await seller.Callback(state);
    Check(redirect.AbsolutePath == "/profile" && github.PkceVerified, "OAuth exchanges code with matching PKCE verifier and redirects to profile");
    var session = await seller.Session();
    var user = session.GetProperty("user");
    var sellerId = user.GetProperty("id").GetGuid();
    Check(user.GetProperty("githubLinked").GetBoolean() && user.GetProperty("githubLogin").GetString() == "test-seller" && !user.GetProperty("demoGitHub").GetBoolean(), "OAuth links the existing Anybyte account");
    Check(!session.ToString().Contains("ghu_test") && !session.ToString().Contains("ghr_test") && !session.ToString().Contains("test-secret"), "Session DTO never exposes GitHub credentials");
    await using (var scope = app.Services.CreateAsyncScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var stored = await db.Users.FindAsync(sellerId);
        Check(stored!.ProtectedToken != null && !stored.ProtectedToken.Contains("ghu_test"), "Tokens are encrypted in EF storage");
        stored.ProtectedToken = dp.CreateProtector("anybyte.github-token.v1").Protect("legacy-token");
        await db.SaveChangesAsync();
    }
    await seller.Json("/api/github/repositories");
    Check(true, "Previously encrypted tokens remain readable without a database migration");
    Check(!string.IsNullOrEmpty(Error(await seller.Callback(state))), "Callback cannot be replayed after OAuth cookie is consumed");
    state = await seller.Begin(github);
    Check(!string.IsNullOrEmpty(Error(await seller.Callback("incorrect-state"))), "State mismatch is rejected");
    state = await seller.Begin(github);
    Check(Error(await seller.Callback(state, "&error=access_denied"))!.Contains("отменили"), "User cancellation produces a friendly error");

    state = await seller.Begin(github);
    var stateCookie = seller.Cookies.GetCookies(new Uri(origin + "/api/github"))["anybyte.github.state"]!;
    var protector = dp.CreateProtector("github-state-v2");
    var decoded = JsonSerializer.Deserialize<GitHubOAuthState>(protector.Unprotect(stateCookie.Value))!;
    stateCookie.Value = protector.Protect(JsonSerializer.Serialize(decoded with { ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-1) }));
    seller.Cookies.Add(new Uri(origin), stateCookie);
    Check(!string.IsNullOrEmpty(Error(await seller.Callback(state))), "Expired OAuth state is rejected");

    state = await other.Begin(github);
    Check(Error(await other.Callback(state))!.Contains("другим аккаунтом"), "The same GitHub cannot link to a different Anybyte account");
    state = await seller.Begin(github);
    github.UserId = 456;
    Check(Error(await seller.Callback(state))!.Contains("уже привязанный"), "Relinking cannot silently replace the seller's GitHub identity");
    github.UserId = 123;

    var repositories = await seller.Json("/api/github/repositories");
    Check(repositories.GetArrayLength() == 101 && github.SecondPageCalls > 0, "Repository picker reads subsequent GitHub pages");
    Check(!repositories.ToString().Contains("test/read-only") && repositories.ToString().Contains("test/private-project"), "Picker includes private repositories and excludes read-only collaborators");
    var listing = new { title = "Private project", tagline = "A complete private project", description = new string('a', 50), price = 1000,
        category = "SaaS", stage = "MVP", assets = new[] { "Исходный код" }, license = "MIT", dependencies = "React",
        rightsConfirmed = true, cover = "orbit", screenshots = Array.Empty<string>(), demoUrl = "" };
    var project = await seller.Json("/api/projects", HttpMethod.Post, listing);
    var projectId = project.GetProperty("id").GetGuid();
    var source = await seller.Json($"/api/projects/{projectId}/repository", HttpMethod.Post, new { repository = "test/private-project" });
    Check(source.GetProperty("languages").GetProperty("TypeScript").GetDecimal() == 90 && source.GetProperty("languages").GetProperty("CSS").GetDecimal() == 10, "Language percentages come from GitHub byte counts");
    Check(source.GetProperty("stack").ToString().Contains("React") && source.GetProperty("commitSha").GetString() == FakeGitHub.Sha, "Stack comes from manifests in the pinned repository snapshot");
    await guest.Json($"/api/projects/{projectId}", expected: 404);
    Check(true, "Connecting a private source does not publish its listing or code");
    github.AllowPush = false;
    await seller.Json($"/api/projects/{projectId}/repository", HttpMethod.Post, new { repository = "test/private-project" }, expected: 403);
    Check(true, "Connecting requires push or admin permission");
    github.AllowPush = true;
    github.ApiError = HttpStatusCode.Unauthorized;
    var apiError = await seller.Json("/api/github/repositories", expected: 409);
    Check(apiError.GetProperty("error").GetString()!.Contains("привязку"), "Revoked GitHub access requests reconnection");
    github.ApiError = null;

    github.ExpiredResponse = true;
    state = await seller.Begin(github);
    await seller.Callback(state);
    await seller.Session();
    var beforeRefresh = github.RefreshCalls;
    await Task.WhenAll(seller.Json("/api/github/repositories"), seller.Json("/api/github/repositories"));
    Check(github.RefreshCalls == beforeRefresh + 1, "Concurrent requests rotate an expired token exactly once");
    github.ExpiredResponse = false;

    state = await guest.Begin(github);
    await guest.Callback(state);
    Check((await guest.Session()).GetProperty("user").GetProperty("id").GetGuid() == sellerId, "GitHub login reuses the linked Anybyte account");
    await seller.Json("/api/github/connection", HttpMethod.Delete, expected: 204);
    connection = await seller.Json("/api/github/connection");
    Check(!connection.GetProperty("linked").GetBoolean(), "Seller can disconnect GitHub while retaining password login");
    await seller.Json("/api/github/repositories", expected: 409);
    Check(true, "Disconnected account no longer accesses repositories");

    using var githubOnly = new BrowserClient(origin);
    github.UserId = 789;
    github.Login = "github-only";
    state = await githubOnly.Begin(github);
    await githubOnly.Callback(state);
    await githubOnly.Session();
    await githubOnly.Json("/api/github/connection", HttpMethod.Delete, expected: 409);
    Check(true, "GitHub-only accounts cannot disconnect their sole login method");

    using var changing = new BrowserClient(origin);
    state = await changing.Begin(github);
    await changing.Register("changed");
    Check(Error(await changing.Callback(state))!.Contains("изменился"), "Switching Anybyte accounts during OAuth is rejected");
    state = await other.Begin(github);
    github.FailToken = true;
    var failure = Error(await other.Callback(state))!;
    Check(!failure.Contains("SECRET_PROVIDER_DETAIL") && !failure.Contains("test-secret"), "Provider errors do not leak secrets or raw descriptions");
    Check(failure.Contains("Код авторизации"), "Expired authorization code has an actionable message");
    foreach (var (code, expected) in new[] {
        ("incorrect_client_credentials", "Client Secret"), ("redirect_uri_mismatch", "Redirect URI"),
        ("bad_refresh_token", "повторно"), ("unverified_user_email", "email"),
        ("UNTRUSTED_PROVIDER_CODE", "GitHub не выдал доступ") })
    {
        github.TokenError = code;
        github.TokenErrorStatus = HttpStatusCode.BadRequest;
        state = await other.Begin(github);
        failure = Error(await other.Callback(state))!;
        Check(failure.Contains(expected) && !failure.Contains("SECRET_PROVIDER_DETAIL") && !failure.Contains("UNTRUSTED_PROVIDER_CODE"),
            "Safe actionable mapping for GitHub token error: " + code);
    }
    github.FailToken = false;
    await AdminRoleChecks.RunAsync(app.Services, origin, Check);
    await OwnerRoleChecks.RunAsync(app.Services, origin, Check);
    await BanChecks.RunAsync(app.Services, origin, github, testClock, Check);
    await CodeAuditChecks.RunAsync(app.Services, origin, builder.Configuration, github, Check);
    await EmailSecurityChecks.RunAsync(app.Services, origin, github, testClock, mail, Check);
    await BackendHardeningChecks.RunAsync(app.Services, origin, testClock, mail, Check);
    await CatalogSearchChecks.RunAsync(app.Services, origin, Check);
    await ArchiveConsistencyChecks.RunAsync(Check);
    await AvatarChecks.RunAsync(app.Services, origin, Check);
    Console.WriteLine($"GitHub, HTTP cancellation, roles, code audit and email security: {passed} checks passed. GitHub, AI and email providers were simulated; no live provider claim.");
}
finally { await app.StopAsync(); }

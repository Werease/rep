using Anybyte.Extensions;
using Anybyte.Interface;
using Anybyte.Servises;
using Anybyte.Hubs;
using Anybyte.Middleware;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: false).AddEnvironmentVariables();
if (builder.Configuration.GetValue<bool>("CheckEmail"))
{
    // SMTP diagnostics must also work without a database or a valid web-host setup.
    using var diagnosticLogging = LoggerFactory.Create(logging => logging.AddSimpleConsole());
    var settings = builder.Configuration.GetSection("Email").Get<Anybyte.Configuration.EmailOptions>() ?? new();
    var sender = new WorkspaceEmailSender(Microsoft.Extensions.Options.Options.Create(settings), diagnosticLogging.CreateLogger<WorkspaceEmailSender>());
    Environment.ExitCode = await sender.CheckConnectionAsync(CancellationToken.None, builder.Configuration.GetValue<bool>("CheckEmailCertificateDetails")) ? 0 : 1;
    return;
}
Directory.CreateDirectory("App_Data/uploads");
Directory.CreateDirectory("App_Data/keys");
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 21 * 1024 * 1024);
builder.Services.AddAnybyte(builder.Configuration, builder.Environment);
var app = builder.Build();
app.UseMiddleware<ApiExceptionMiddleware>();
app.UseForwardedHeaders();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseRouting();
app.UseRateLimiter();
app.UseMiddleware<BanExpiryMiddleware>();
app.UseAuthentication();
app.UseMiddleware<AccountBanMiddleware>();
app.UseAuthorization();
app.UseMiddleware<CsrfMiddleware>();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapControllers();
app.MapHub<ChatHub>("/hubs/chat");
app.MapFallbackToController("{*path:nonfile}", "Index", "Spa");
await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<IDatabaseInitializer>().InitializeAsync();
}

if (app.Configuration.GetValue<bool>("InitializeOnly"))
{
    Console.WriteLine("Database initialization completed without starting the HTTP server.");
    return;
}
app.Run();

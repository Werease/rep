using Anybyte.Data;
using Anybyte.Interface;
using Anybyte.Mappings;
using Anybyte.Servises;
using Anybyte.BackgroundServices;
using Anybyte.Configuration;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Threading.RateLimiting;

namespace Anybyte.Extensions;
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAnybyte(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        if (configuration.GetValue<bool>("Demo:Enabled") && !environment.IsDevelopment())
            throw new InvalidOperationException("Demo mode is allowed only in Development. Set Demo__Enabled=false for deployment.");
        services.AddControllers().ConfigureApiBehaviorOptions(options =>
        {
            options.InvalidModelStateResponseFactory = _ => new BadRequestObjectResult(new { error = "Проверьте обязательные поля, допустимые значения и ограничения длины." });
        });
        services.AddHttpContextAccessor();
        services.Configure<Microsoft.AspNetCore.Builder.ForwardedHeadersOptions>(options => TrustedProxyConfiguration.Apply(options, configuration));
        services.Configure<GitHubOptions>(configuration.GetSection("GitHub"));
        services.Configure<AiAuditOptions>(configuration.GetSection("AI"));
        services.Configure<EmailOptions>(configuration.GetSection("Email"));
        services.Configure<FormOptions>(options => options.MultipartBodyLengthLimit = 21 * 1024 * 1024);
        if (configuration["Database:Provider"] == "Postgres")
        {
            services.AddDbContext<PostgresAppDb>(options => options.UseNpgsql(configuration.GetConnectionString("Default")));
            services.AddScoped<AppDb>(sp => sp.GetRequiredService<PostgresAppDb>());
        }
        else services.AddDbContext<AppDb>(options => options.UseSqlite(configuration.GetConnectionString("Default")));
        services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo("App_Data/keys")).SetApplicationName("anybyte");
        services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-TOKEN";
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        });
        services.AddScoped<SessionCookieEvents>();
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
        {
            options.Cookie.Name = "anybyte.session";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.SecurePolicy = environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
            options.EventsType = typeof(SessionCookieEvents);
        });
        services.AddAuthorization();
        services.AddSignalR(options => options.MaximumReceiveMessageSize = 4096);
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = 429;
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context => RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "local", _ => new() { PermitLimit = 240, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
            options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "local", _ => new() { PermitLimit = 20, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
        });
        services.AddHttpClient("github", client =>
        {
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Anybyte-MVP/1.0");
            client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            client.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
            client.Timeout = TimeSpan.FromSeconds(45);
        });
        services.AddHttpClient();
        services.AddHttpClient("github-oauth", client =>
        {
            client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
            client.Timeout = TimeSpan.FromSeconds(30);
        });
        services.AddScoped<IGitHubTokenService, GitHubTokenService>();
        services.AddScoped<IAccessService, AccessService>();
        services.AddScoped<IRoleManagementLock, RoleManagementLock>();
        services.AddScoped<IDatabaseLock, DatabaseLock>();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IUserBanService, UserBanService>();
        services.AddScoped<IProjectMapper, ProjectMapper>();
        services.AddScoped<IProjectAssetService, ProjectAssetService>();
        services.AddScoped<IRepositoryService, RepositoryService>();
        services.AddScoped<ISessionService, SessionService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IEmailSender, WorkspaceEmailSender>();
        services.AddScoped<IAccountSecurityService, AccountSecurityService>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<IUsersService, UsersService>();
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<IProjectsService, ProjectsService>();
        services.AddScoped<IFavoritesService, FavoritesService>();
        services.AddScoped<IProjectSourcesService, ProjectSourcesService>();
        services.AddScoped<IMediaService, MediaService>();
        services.AddScoped<IAuditsService, AuditsService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IConversationsService, ConversationsService>();
        services.AddScoped<IMessagesService, MessagesService>();
        services.AddScoped<IReportsService, ReportsService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddScoped<IGitHubService, GitHubService>();
        services.AddScoped<IAuditProcessingService, AuditProcessingService>();
        // Per-request CTS covers headers AND streaming body; no conflicting HttpClient timeout.
        services.AddHttpClient("ai-audit", client => client.Timeout = Timeout.InfiniteTimeSpan);
        services.AddScoped<ICodeAuditService, CodeAuditService>();
        services.AddScoped<IOutboxDeliveryService, OutboxDeliveryService>();
        services.AddScoped<IDatabaseInitializer, DatabaseInitializer>();
        services.AddHostedService<AuditWorker>();
        services.AddHostedService<OutboxWorker>();
        services.AddHostedService<BanExpiryWorker>();
        services.AddHostedService<EmailChallengeCleanupWorker>();
        services.AddScoped<FileCleanupService>();
        services.AddScoped<ProjectViewService>();
        services.AddHostedService<FileCleanupWorker>();
        return services;
    }
}

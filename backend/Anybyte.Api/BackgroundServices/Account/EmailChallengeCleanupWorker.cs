using Anybyte.Data;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.BackgroundServices;

public sealed class EmailChallengeCleanupWorker(IServiceScopeFactory scopes, ILogger<EmailChallengeCleanupWorker> logger, TimeProvider clock) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    await using var scope = scopes.CreateAsyncScope();
                    var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                    var cutoff = clock.GetUtcNow().UtcDateTime.AddDays(-1);
                    await db.EmailChallenges.Where(x => x.ExpiresAt < cutoff).ExecuteDeleteAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                catch { logger.LogError("Email challenge cleanup failed; will retry"); }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }
}

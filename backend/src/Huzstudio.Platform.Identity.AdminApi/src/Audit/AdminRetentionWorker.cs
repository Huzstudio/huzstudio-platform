using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.AdminApi;

internal sealed class AdminRetentionWorker(IServiceScopeFactory scopes, ILogger<AdminRetentionWorker> logger, TimeProvider clock) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope(); var database = scope.ServiceProvider.GetRequiredService<AdminIdentityDbContext>();
                DateTimeOffset now = clock.GetUtcNow(), cutoff = now.AddDays(-90);
                await database.SiteVisits.Where(row => row.CreatedAt < now.AddDays(-30)).OrderBy(row => row.CreatedAt).Take(5000).ExecuteDeleteAsync(stoppingToken);
                await database.Audit.Where(row => row.OccurredAt < cutoff).OrderBy(row => row.OccurredAt).Take(100).ExecuteDeleteAsync(stoppingToken);
                await database.Sessions.Where(row => row.ExpiresAt < cutoff).OrderBy(row => row.ExpiresAt).Take(100).ExecuteDeleteAsync(stoppingToken);
                await database.Challenges.Where(row => row.ExpiresAt < now).OrderBy(row => row.ExpiresAt).Take(100).ExecuteDeleteAsync(stoppingToken);
                await database.Notifications.Where(row => row.CreatedAt < now.AddDays(-30)).OrderBy(row => row.CreatedAt).Take(500).ExecuteDeleteAsync(stoppingToken);
                await database.Deployments.Where(row => row.StartedAt < now.AddDays(-365)).OrderBy(row => row.StartedAt).Take(100).ExecuteDeleteAsync(stoppingToken);
                await database.Approvals.Where(row => row.RequestedAt < cutoff.AddDays(-275) && row.Status != "pending").OrderBy(row => row.RequestedAt).Take(100).ExecuteDeleteAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception) { logger.LogWarning(new EventId(3102, "AdminRetentionDeferred"), "Admin retention deferred."); }
            try { await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
        }
    }
}

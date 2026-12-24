using Microsoft.EntityFrameworkCore;
using OpenIddict.Abstractions;

namespace Huzstudio.Platform.Identity.PublicApi;

internal sealed class IdentityRetentionWorker(IServiceScopeFactory scopes, ILogger<IdentityRetentionWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var database = scope.ServiceProvider.GetRequiredService<PublicIdentityDbContext>();
                await scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>().PruneAsync(DateTimeOffset.UtcNow.AddDays(-1), stoppingToken);
                await scope.ServiceProvider.GetRequiredService<IOpenIddictAuthorizationManager>().PruneAsync(DateTimeOffset.UtcNow.AddDays(-1), stoppingToken);
                var cutoff = DateTimeOffset.UtcNow.AddDays(-90);
                await database.ManagementAudit.Where(row => row.OccurredAt < cutoff).OrderBy(row => row.OccurredAt).Take(100).ExecuteDeleteAsync(stoppingToken);
                await database.ManagementReceipts.Where(row => row.CreatedAt < DateTimeOffset.UtcNow.AddMinutes(-5)).OrderBy(row => row.CreatedAt).Take(100).ExecuteDeleteAsync(stoppingToken);
                await database.AuditEvents.Where(row => row.OccurredAt < cutoff).OrderBy(row => row.OccurredAt).Take(100).ExecuteDeleteAsync(stoppingToken);
                await database.Sessions.Where(row => row.ExpiresAt < cutoff).OrderBy(row => row.ExpiresAt).Take(100).ExecuteDeleteAsync(stoppingToken);
                await database.Challenges.Where(row => row.ExpiresAt < DateTimeOffset.UtcNow).OrderBy(row => row.ExpiresAt).Take(100).ExecuteDeleteAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception) { logger.LogWarning(new EventId(3002, "IdentityRetentionDeferred"), "Identity retention deferred."); }
            try { await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
        }
    }
}

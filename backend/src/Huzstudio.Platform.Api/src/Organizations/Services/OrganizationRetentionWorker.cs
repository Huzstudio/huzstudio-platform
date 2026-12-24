using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Api;

internal sealed class OrganizationRetentionWorker(IServiceScopeFactory scopes, ILogger<OrganizationRetentionWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope(); var database = scope.ServiceProvider.GetRequiredService<OrganizationsDbContext>();
                await database.Audit.Where(row => row.OccurredAt < DateTimeOffset.UtcNow.AddDays(-90)).OrderBy(row => row.OccurredAt).Take(100).ExecuteDeleteAsync(stoppingToken);
                await database.Receipts.Where(row => row.CreatedAt < DateTimeOffset.UtcNow.AddMinutes(-5)).OrderBy(row => row.CreatedAt).Take(100).ExecuteDeleteAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception) { logger.LogWarning(new EventId(3201, "OrganizationRetentionDeferred"), "Organization retention deferred."); }
            try { await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
        }
    }
}

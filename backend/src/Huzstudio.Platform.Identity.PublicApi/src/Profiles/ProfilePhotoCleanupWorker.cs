using Huzstudio.Platform.Media;
using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.PublicApi;

internal sealed class ProfilePhotoCleanupWorker(IServiceScopeFactory scopes, ILogger<ProfilePhotoCleanupWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var store = scope.ServiceProvider.GetRequiredService<IImageStore>();
                if (store.Available)
                {
                    var database = scope.ServiceProvider.GetRequiredService<PublicIdentityDbContext>();
                    var cutoff = DateTimeOffset.UtcNow.AddHours(-1);
                    await using var transaction = await database.Database.BeginTransactionAsync(stoppingToken);
                    var rows = await database.PhotoObjects.FromSqlInterpolated($"SELECT * FROM \"PhotoObjects\" WHERE \"PendingDelete\" = TRUE AND \"CreatedAt\" < {cutoff} ORDER BY \"CreatedAt\" LIMIT 10 FOR UPDATE SKIP LOCKED").ToListAsync(stoppingToken);
                    foreach (var row in rows)
                    {
                        if (await database.Profiles.AnyAsync(profile => profile.PhotoKey == row.Key, stoppingToken)) { continue; }
                        await store.DeleteAsync(row.Key, stoppingToken); database.PhotoObjects.Remove(row);
                    }
                    await database.SaveChangesAsync(stoppingToken); await transaction.CommitAsync(stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception) { logger.LogWarning(new EventId(3004, "ProfilePhotoCleanupDeferred"), "Profile photo cleanup deferred."); }
            try { await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
        }
    }
}

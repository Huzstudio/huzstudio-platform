using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.AdminApi;

internal sealed class AdminOutboxWorker(IServiceScopeFactory scopes, ILogger<AdminOutboxWorker> logger, TimeProvider clock) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        int failures = 0;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var database = scope.ServiceProvider.GetRequiredService<AdminIdentityDbContext>();
                var delivery = scope.ServiceProvider.GetRequiredService<IAdminMessageDelivery>();
                var protection = scope.ServiceProvider.GetRequiredService<AdminMessageProtection>();
                delivery.RemoveExpired(); DateTimeOffset now = clock.GetUtcNow();
                await database.Outbox.Where(row => row.ExpiresAt <= now).OrderBy(row => row.Id).Take(100).ExecuteDeleteAsync(stoppingToken);
                await using var transaction = await database.Database.BeginTransactionAsync(stoppingToken);
                var rows = await database.Outbox.FromSqlInterpolated($"SELECT * FROM \"Outbox\" WHERE \"DeliveredAt\" IS NULL AND \"ExpiresAt\" > {now} ORDER BY \"CreatedAt\" LIMIT 10 FOR UPDATE SKIP LOCKED").ToListAsync(stoppingToken);
                foreach (var row in rows)
                {
                    bool active = await database.Challenges.AnyAsync(challenge => challenge.UserId == row.UserId && challenge.Purpose == row.Purpose && challenge.TokenHash == row.TokenHash && challenge.ExpiresAt > now
                        && database.Users.Any(user => user.Id == row.UserId && !user.Disabled && (row.Purpose == "invitation" ? !user.EmailConfirmed : user.EmailConfirmed)), stoppingToken);
                    if (!active) { database.Outbox.Remove(row); continue; }
                    await delivery.DeliverAsync(row.Id, protection.Unprotect(row.ProtectedPayload), stoppingToken); row.DeliveredAt = clock.GetUtcNow();
                }
                await database.SaveChangesAsync(stoppingToken); await transaction.CommitAsync(stoppingToken); failures = 0;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception) { failures = Math.Min(5, failures + 1); logger.LogWarning(new EventId(3101, "AdminDeliveryDeferred"), "Admin delivery deferred."); }
            try { await Task.Delay(TimeSpan.FromSeconds(failures == 0 ? 1 : Math.Min(30, 1 << failures)), stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
        }
    }
}

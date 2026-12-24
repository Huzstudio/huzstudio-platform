using Microsoft.EntityFrameworkCore;
namespace Huzstudio.Platform.Identity.PublicApi;

internal sealed class MailWorker(IServiceScopeFactory scopes, TimeProvider clock, ILogger<MailWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await DispatchAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception) { logger.LogWarning(new EventId(3010, "MailQueueDeferred"), "Mail queue processing deferred."); }
            try { await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
        }
    }
    internal async Task DispatchAsync(CancellationToken token)
    {
        await using var scope = scopes.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<PublicIdentityDbContext>();
        var now = clock.GetUtcNow();
        await database.MailMessages.Where(row => row.CreatedAt < now.AddDays(-90)).ExecuteDeleteAsync(token);
        await database.MailMessages.Where(row => row.Purpose == "manual" && row.ExpiresAt <= now && (row.Status == "queued" || row.Status == "retrying"))
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.Status, "expired").SetProperty(row => row.ProtectedBody, (string?)null), token);
        await database.MailMessages.Where(row => row.ExpiresAt <= now && row.ProtectedBody != null)
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.ProtectedBody, (string?)null), token);
        await using var transaction = await database.Database.BeginTransactionAsync(token);
        var rows = await database.MailMessages.FromSqlInterpolated($"SELECT * FROM \"MailMessages\" WHERE \"Purpose\" = 'manual' AND \"Status\" IN ('queued', 'retrying') AND \"NextAttemptAt\" <= {now} AND \"ExpiresAt\" > {now} ORDER BY \"CreatedAt\" LIMIT 10 FOR UPDATE SKIP LOCKED")
            .ToListAsync(token);
        foreach (var row in rows)
        {
            row.Version = Guid.NewGuid();
            bool eligible = await database.Users.AnyAsync(user => user.Id == row.UserId && user.Email == row.Recipient && user.EmailConfirmed && !user.Disabled, token);
            if (!eligible) { row.Status = "cancelled"; row.LastError = "recipient_ineligible"; row.ProtectedBody = null; continue; }
            row.Attempts++;
            try
            {
                using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token); deadline.CancelAfter(TimeSpan.FromSeconds(5));
                await scope.ServiceProvider.GetRequiredService<MailDelivery>().SendAsync(row, scope.ServiceProvider.GetRequiredService<MailProtection>().Unprotect(row.ProtectedBody!), deadline.Token);
                row.Status = "accepted"; row.AcceptedAt = clock.GetUtcNow(); row.LastError = null; row.ProtectedBody = null;
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
            catch (Exception)
            {
                row.LastError = "transport_unavailable"; row.Status = row.Attempts >= 5 ? "failed" : "retrying";
                row.NextAttemptAt = clock.GetUtcNow().AddMinutes(Math.Min(30, 1 << row.Attempts));
            }
        }
        await database.SaveChangesAsync(token); await transaction.CommitAsync(token);
    }
}

using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.PublicApi;

internal sealed class ConfirmationOutboxDispatcher(IServiceScopeFactory scopes, TimeProvider clock,
    ILogger<ConfirmationOutboxDispatcher> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        int failures = 0;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await DispatchAsync(stoppingToken);
                failures = 0;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception)
            {
                failures = Math.Min(failures + 1, 5);
                logger.LogWarning(new EventId(3001, "ConfirmationDeliveryDeferred"), "Confirmation delivery deferred.");
            }
            try { await Task.Delay(TimeSpan.FromSeconds(failures == 0 ? 1 : Math.Min(30, 1 << failures)), stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
        }
    }

    private async Task DispatchAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<PublicIdentityDbContext>();
        var delivery = scope.ServiceProvider.GetRequiredService<IConfirmationDelivery>();
        delivery.RemoveExpired();
        DateTimeOffset now = clock.GetUtcNow();
        await database.MailMessages.Where(row => row.Purpose != "manual" && row.ExpiresAt <= now && (row.Status == "queued" || row.Status == "retrying"))
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.Status, "expired"), cancellationToken);
        await database.MailMessages.Where(row => row.Purpose != "manual" && (row.Status == "queued" || row.Status == "retrying")
            && !database.ConfirmationOutbox.Any(message => message.Id == row.Id))
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.Status, "cancelled").SetProperty(row => row.LastError, "challenge_invalidated"), cancellationToken);
        await database.ConfirmationOutbox.Where(row => row.ExpiresAt <= now).OrderBy(row => row.Id).Take(100).ExecuteDeleteAsync(cancellationToken);
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var rows = await database.ConfirmationOutbox.FromSqlInterpolated($"SELECT * FROM \"ConfirmationOutbox\" WHERE \"DeliveredAt\" IS NULL AND \"ExpiresAt\" > {now} AND NOT EXISTS (SELECT 1 FROM \"MailMessages\" m WHERE m.\"Id\" = \"ConfirmationOutbox\".\"Id\" AND (m.\"Status\" = 'failed' OR m.\"NextAttemptAt\" > {now})) ORDER BY \"CreatedAt\" LIMIT 10 FOR UPDATE SKIP LOCKED")
            .ToListAsync(cancellationToken);
        var protection = scope.ServiceProvider.GetRequiredService<ConfirmationProtection>();
        foreach (var row in rows)
        {
            var journal = await database.MailMessages.SingleOrDefaultAsync(message => message.Id == row.Id, cancellationToken);
            if (journal is null)
            {
                var payload = protection.Unprotect(row.ProtectedPayload);
                journal = new MailMessage
                {
                    Id = row.Id,
                    UserId = row.UserId,
                    Recipient = payload.Email,
                    Subject = "Huzstudio — " + PublicAuthEmailCatalog.ForPurpose(row.Purpose).Subject,
                    Purpose = row.Purpose,
                    CreatedAt = row.CreatedAt,
                    NextAttemptAt = now,
                    ExpiresAt = row.ExpiresAt
                };
                database.MailMessages.Add(journal);
            }
            if (journal.Status == "failed" || journal.NextAttemptAt > now) { continue; }
            string? active = row.Purpose == "confirmation" ? await database.Users.Where(user => user.Id == row.UserId && !user.EmailConfirmed)
                .Select(user => user.ConfirmationTokenHash).SingleOrDefaultAsync(cancellationToken)
                : await database.Challenges.Where(challenge => challenge.UserId == row.UserId && challenge.Purpose == row.Purpose && challenge.ExpiresAt > now)
                    .Select(challenge => challenge.TokenHash).SingleOrDefaultAsync(cancellationToken);
            if (active != row.TokenHash)
            {
                journal.Status = "cancelled"; journal.LastError = "challenge_invalidated"; journal.Version = Guid.NewGuid();
                database.ConfirmationOutbox.Remove(row);
                continue;
            }
            journal.Attempts++; journal.Version = Guid.NewGuid();
            try
            {
                using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken); deadline.CancelAfter(TimeSpan.FromSeconds(5));
                await delivery.DeliverAsync(row.Id, protection.Unprotect(row.ProtectedPayload), deadline.Token);
                row.DeliveredAt = clock.GetUtcNow(); journal.AcceptedAt = row.DeliveredAt; journal.Status = "accepted"; journal.LastError = null;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
            catch (Exception)
            {
                journal.LastError = "transport_unavailable"; journal.Status = journal.Attempts >= 5 ? "failed" : "retrying";
                journal.NextAttemptAt = clock.GetUtcNow().AddSeconds(Math.Min(60, 5 * (1 << journal.Attempts)));
            }
        }
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}

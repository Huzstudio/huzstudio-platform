using System.Text.Json;
using Huzstudio.Platform.Hosting;
using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.PublicApi;

/// <summary>Aggregate-only account statistics and sign-in signals, plus administrator-scheduled erasure.</summary>
internal static class PublicOperatorInsightsEndpoints
{
    internal static void MapPublicOperatorInsights(this WebApplication app, ManagementAssertion assertions)
    {
        app.MapGet("/internal/admin/v1/users/stats", async (HttpContext context, PublicIdentityDbContext database) =>
        {
            if (await PublicUserManagementEndpoints.ActorAsync(assertions, context, "public-users.stats", []) is null) { return Results.Unauthorized(); }
            var token = context.RequestAborted; var now = DateTimeOffset.UtcNow;
            var users = database.Users.AsNoTracking();
            // Registration dates come from the identity audit trail, which is retained for a bounded period.
            var registrations = database.AuditEvents.AsNoTracking().Where(row => row.Event == "registered");
            return Results.Ok(new
            {
                total = await users.CountAsync(token),
                confirmed = await users.CountAsync(row => row.EmailConfirmed, token),
                disabled = await users.CountAsync(row => row.Disabled, token),
                frozen = await users.CountAsync(row => row.FrozenAt != null, token),
                deletionScheduled = await users.CountAsync(row => row.DeletionScheduledAt != null, token),
                mfaEnabled = await users.CountAsync(row => row.TwoFactorEnabled, token),
                registeredLast7Days = await registrations.CountAsync(row => row.OccurredAt >= now.AddDays(-7), token),
                registeredLast30Days = await registrations.CountAsync(row => row.OccurredAt >= now.AddDays(-30), token),
                activeSessions = await database.Sessions.CountAsync(row => row.RevokedAt == null && row.ExpiresAt > now, token),
                marketingOptIn = await database.MailPreferences.CountAsync(row => row.MarketingOptIn, token),
                checkedAt = now
            });
        });
        app.MapGet("/internal/admin/v1/security/signals", async (HttpContext context, PublicIdentityDbContext database) =>
        {
            if (await PublicUserManagementEndpoints.ActorAsync(assertions, context, "public-security.read", []) is null) { return Results.Unauthorized(); }
            var token = context.RequestAborted; var now = DateTimeOffset.UtcNow; var day = now.AddDays(-1); var week = now.AddDays(-7);
            var failures = database.AuditEvents.AsNoTracking().Where(row => row.Event == "login_failed" || row.Event == "mfa_proof_failed" || row.Event == "account_lifecycle_proof_failed");
            var recent = await failures.Where(row => row.OccurredAt >= week).OrderByDescending(row => row.OccurredAt).Select(row => row.OccurredAt).Take(20000).ToArrayAsync(token);
            var series = recent.GroupBy(value => value.UtcDateTime.Date).OrderBy(group => group.Key).Select(group => new { date = DateOnly.FromDateTime(group.Key), count = group.Count() }).ToArray();
            return Results.Ok(new
            {
                failedLast24Hours = await failures.CountAsync(row => row.OccurredAt >= day, token),
                failedLast7Days = await failures.CountAsync(row => row.OccurredAt >= week, token),
                distinctTargetsLast24Hours = await failures.Where(row => row.OccurredAt >= day).Select(row => row.UserId).Distinct().CountAsync(token),
                lockedAccounts = await database.Users.CountAsync(row => row.LockoutEnd > now, token),
                passwordResetsLast7Days = await database.AuditEvents.CountAsync(row => row.Event == "password_reset" && row.OccurredAt >= week, token),
                daily = series
            });
        });
        app.MapPost("/internal/admin/v1/users/{id:guid}/deletion", async (Guid id, HttpContext context, PublicIdentityDbContext database, PublicSessionService sessions) =>
        {
            var token = context.RequestAborted;
            using var memory = new MemoryStream(); await context.Request.Body.CopyToAsync(memory, token); byte[] body = memory.ToArray();
            string? actor = await PublicUserManagementEndpoints.ActorAsync(assertions, context, "public-users.delete", body);
            if (actor is null) { return Results.Unauthorized(); }
            string? action;
            try { using var json = JsonDocument.Parse(body); action = json.RootElement.GetProperty("action").GetString(); }
            catch (Exception error) when (error is JsonException or KeyNotFoundException or InvalidOperationException) { return Results.BadRequest(); }
            if (action is not ("schedule" or "cancel")) { return Results.BadRequest(); }
            await using var transaction = await database.Database.BeginTransactionAsync(token);
            var user = await database.Users.FromSqlInterpolated($"SELECT * FROM \"AspNetUsers\" WHERE \"Id\" = {id.ToString()} FOR UPDATE").SingleOrDefaultAsync(token);
            if (user is null) { return Results.NotFound(); }
            await database.Entry(user).ReloadAsync(token);
            database.ManagementReceipts.Add(new() { Id = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(context.Request.Headers.Authorization.ToString()))) });
            try { await database.SaveChangesAsync(token); }
            catch (DbUpdateException error) when (error.InnerException is Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation }) { return Results.Conflict(); }
            var now = DateTimeOffset.UtcNow;
            if (action == "schedule")
            {
                if (user.DeletionScheduledAt is not null) { return Results.Conflict(); }
                // Same 14-day window as self-service (ADR-0030); access is closed so a sign-in cannot silently cancel an operator-scheduled erasure.
                user.DeletionRequestedAt = now; user.DeletionScheduledAt = now.AddDays(14); user.Disabled = true;
                await sessions.RevokeAllAsync(user, token);
                await database.Challenges.Where(row => row.UserId == user.Id).ExecuteDeleteAsync(token);
                database.ManagementAudit.Add(new() { ActorId = actor, UserId = user.Id, Action = "deletion_scheduled" });
                database.AuditEvents.Add(new() { UserId = user.Id, Event = "administration_deletion_scheduled" });
            }
            else
            {
                if (user.DeletionScheduledAt is null || user.DeletionScheduledAt <= now) { return Results.Conflict(); }
                user.DeletionRequestedAt = null; user.DeletionScheduledAt = null;
                database.ManagementAudit.Add(new() { ActorId = actor, UserId = user.Id, Action = "deletion_cancelled" });
                database.AuditEvents.Add(new() { UserId = user.Id, Event = "administration_deletion_cancelled" });
            }
            await database.SaveChangesAsync(token); await transaction.CommitAsync(token);
            return Results.NoContent();
        });
    }
}

using Huzstudio.Platform.Identity.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OpenIddict.Abstractions;
using OpenIddict.EntityFrameworkCore.Models;

namespace Huzstudio.Platform.Identity.PublicApi;

internal sealed class AccountLifecycleService(PublicIdentityDbContext database, UserManager<PublicUser> users,
    PublicSessionService sessions, IdentityMfaVault<PublicUser> mfa, TimeProvider clock,
    IOpenIddictTokenManager tokens, IOpenIddictAuthorizationManager authorizations)
{
    internal async Task<bool> RequestAsync(string userId, AccountLifecycleRequest proof, bool delete, CancellationToken token)
    {
        if (!RegistrationInput.Password(proof.CurrentPassword)) { return false; }
        await using var transaction = await database.Database.BeginTransactionAsync(token);
        var user = await database.Users.FromSqlInterpolated($"SELECT * FROM \"AspNetUsers\" WHERE \"Id\" = {userId} FOR UPDATE").SingleOrDefaultAsync(token);
        if (user is null) { return false; }
        await database.Entry(user).ReloadAsync(token);
        if (user.Disabled || user.FrozenAt is not null || user.DeletionRequestedAt is not null || !user.EmailConfirmed || await users.IsLockedOutAsync(user)) { return false; }
        if (!await users.CheckPasswordAsync(user, proof.CurrentPassword!) || user.TwoFactorEnabled && !await mfa.VerifyAsync(user, proof.Code, proof.RecoveryCode))
        {
            await users.AccessFailedAsync(user); database.AuditEvents.Add(new() { UserId = userId, Event = "account_lifecycle_proof_failed" });
            await database.SaveChangesAsync(token); await transaction.CommitAsync(token); return false;
        }
        await sessions.RevokeAllAsync(user, token);
        var now = clock.GetUtcNow();
        if (delete) { user.DeletionRequestedAt = now; user.DeletionScheduledAt = now.AddDays(14); }
        else { user.FrozenAt = now; }
        database.AuditEvents.Add(new() { UserId = userId, Event = delete ? "account_deletion_requested" : "account_frozen" });
        await database.SaveChangesAsync(token); await transaction.CommitAsync(token); return true;
    }

    internal async Task PurgeDueAsync(CancellationToken token)
    {
        // Login and deletion serialize on the same user row; the deadline cannot be extended
        // by a failed login or revived after it has elapsed, even while the worker is delayed.
        var now = clock.GetUtcNow();
        await using var transaction = await database.Database.BeginTransactionAsync(token);
        var due = await database.Users.FromSqlInterpolated($"SELECT * FROM \"AspNetUsers\" WHERE \"DeletionScheduledAt\" <= {now} ORDER BY \"DeletionScheduledAt\" LIMIT 25 FOR UPDATE SKIP LOCKED").ToListAsync(token);
        foreach (var user in due)
        {
            // Serialize photo replacement with erasure so the final referenced object is always queued.
            var profile = await database.Profiles.FromSqlInterpolated($"SELECT * FROM \"Profiles\" WHERE \"UserId\" = {user.Id} FOR UPDATE").SingleOrDefaultAsync(token);
            string? key = profile?.PhotoKey;
            if (key is not null) { await database.PhotoObjects.Where(row => row.Key == key).ExecuteUpdateAsync(set => set.SetProperty(row => row.PendingDelete, true), token); }
            await tokens.RevokeBySubjectAsync(user.Id, token);
            await authorizations.RevokeBySubjectAsync(user.Id, token);
            await database.Set<OpenIddictEntityFrameworkCoreToken>().Where(row => row.Subject == user.Id).ExecuteDeleteAsync(token);
            await database.Set<OpenIddictEntityFrameworkCoreAuthorization>().Where(row => row.Subject == user.Id).ExecuteDeleteAsync(token);
            await database.MailMessages.Where(row => row.UserId == user.Id).ExecuteDeleteAsync(token);
            await database.ManagementAudit.Where(row => row.UserId == user.Id).ExecuteDeleteAsync(token);
            await database.AuditEvents.Where(row => row.UserId == user.Id).ExecuteDeleteAsync(token);
            // Profile, challenges, outbox, sessions, identity claims/logins/tokens cascade.
            database.Users.Remove(user);
        }
        await database.SaveChangesAsync(token); await transaction.CommitAsync(token);
    }
}

using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Huzstudio.Platform.Identity.PublicApi;

internal sealed class AccountRecoveryService(PublicIdentityDbContext database, UserManager<PublicUser> users,
    PublicSessionService sessions, ConfirmationProtection protection, TimeProvider clock)
{
    internal async Task RequestResetAsync(string email, CancellationToken token)
    {
        string? normalized = users.NormalizeEmail(email);
        string? id = await database.Users.Where(user => user.NormalizedEmail == normalized).Select(user => user.Id).SingleOrDefaultAsync(token);
        if (id is null) { return; }
        await using var transaction = await database.Database.BeginTransactionAsync(token);
        var user = await LockUserAsync(id, token);
        if (user is null || !user.EmailConfirmed || user.Disabled || user.DeletionScheduledAt <= clock.GetUtcNow() || !await CanQueueAsync(id, "password-reset", token)) { return; }
        await QueueAsync(user, "password-reset", user.Email!, await users.GeneratePasswordResetTokenAsync(user), null, token);
        await transaction.CommitAsync(token);
    }
    internal async Task<bool> ResetAsync(CompletePasswordResetRequest request, CancellationToken cancellationToken)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var user = await LockUserAsync(request.UserId!, cancellationToken);
        var challenge = await ChallengeAsync(request.UserId!, "password-reset", request.Token!, cancellationToken);
        if (user is null || !user.EmailConfirmed || user.Disabled || user.DeletionScheduledAt <= clock.GetUtcNow() || challenge is null) { return false; }
        if (!(await users.ResetPasswordAsync(user, request.Token!, request.Password!)).Succeeded) { return false; }
        await sessions.RevokeAllAsync(user, cancellationToken);
        database.Challenges.Remove(challenge);
        database.AuditEvents.Add(new() { UserId = user.Id, Event = "password_reset" });
        await database.SaveChangesAsync(cancellationToken); await transaction.CommitAsync(cancellationToken);
        return true;
    }
    internal async Task<bool> ChangePasswordAsync(string id, ChangePasswordRequest request, CancellationToken token)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(token);
        var user = await LockUserAsync(id, token);
        if (user is null || !user.EmailConfirmed || user.Disabled || user.DeletionScheduledAt <= clock.GetUtcNow() || !(await users.ChangePasswordAsync(user, request.CurrentPassword!, request.NewPassword!)).Succeeded) { return false; }
        await sessions.RevokeAllAsync(user, token);
        await database.Challenges.Where(row => row.UserId == user.Id).ExecuteDeleteAsync(token);
        database.AuditEvents.Add(new() { UserId = user.Id, Event = "password_changed" });
        await database.SaveChangesAsync(token); await transaction.CommitAsync(token); return true;
    }
    internal async Task<bool> RequestEmailChangeAsync(string id, ChangeEmailRequest request, CancellationToken token)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(token);
        var user = await LockUserAsync(id, token);
        if (user is null || !user.EmailConfirmed || user.Disabled || user.DeletionScheduledAt <= clock.GetUtcNow() || !await users.CheckPasswordAsync(user, request.Password!)) { return false; }
        string destination = request.Email!.Trim();
        string? normalized = users.NormalizeEmail(destination);
        if (await database.Users.AnyAsync(user => user.NormalizedEmail == normalized, token) || !await CanQueueAsync(id, "email-change", token)) { return true; }
        await QueueAsync(user, "email-change", destination, await users.GenerateChangeEmailTokenAsync(user, destination), destination, token);
        await transaction.CommitAsync(token); return true;
    }
    internal async Task<bool> CompleteEmailChangeAsync(CompleteEmailChangeRequest request, CancellationToken token)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(token);
        var user = await LockUserAsync(request.UserId!, token);
        var challenge = await ChallengeAsync(request.UserId!, "email-change", request.Token!, token);
        if (user is null || !user.EmailConfirmed || user.Disabled || user.DeletionScheduledAt <= clock.GetUtcNow() || challenge?.Destination is null) { return false; }
        try
        {
            if (!(await users.ChangeEmailAsync(user, challenge.Destination, request.Token!)).Succeeded || !(await users.SetUserNameAsync(user, challenge.Destination)).Succeeded) { return false; }
            await sessions.RevokeAllAsync(user, token);
            database.Challenges.Remove(challenge);
            database.AuditEvents.Add(new() { UserId = user.Id, Event = "email_changed" });
            await database.SaveChangesAsync(token); await transaction.CommitAsync(token); return true;
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }) { return false; }
    }
    private Task<PublicUser?> LockUserAsync(string id, CancellationToken token) => database.Users
        .FromSqlInterpolated($"SELECT * FROM \"AspNetUsers\" WHERE \"Id\" = {id} FOR UPDATE").SingleOrDefaultAsync(token);
    private async Task<bool> CanQueueAsync(string id, string purpose, CancellationToken token) => !await database.Challenges.AnyAsync(
        row => row.UserId == id && row.Purpose == purpose && row.CreatedAt > clock.GetUtcNow() - RegistrationPolicy.ResendInterval, token);
    private async Task<AccountChallenge?> ChallengeAsync(string id, string purpose, string value, CancellationToken token)
    {
        var row = await database.Challenges.SingleOrDefaultAsync(row => row.UserId == id && row.Purpose == purpose, token);
        return row is not null && row.ExpiresAt > clock.GetUtcNow() && CryptographicOperations.FixedTimeEquals(Convert.FromHexString(row.TokenHash), Hash(value)) ? row : null;
    }
    private async Task QueueAsync(PublicUser user, string purpose, string email, string value, string? destination, CancellationToken token)
    {
        await database.Challenges.Where(row => row.UserId == user.Id && row.Purpose == purpose).ExecuteDeleteAsync(token);
        await database.ConfirmationOutbox.Where(row => row.UserId == user.Id && row.Purpose == purpose && row.DeliveredAt == null).ExecuteDeleteAsync(token);
        DateTimeOffset now = clock.GetUtcNow(), expires = now.AddMinutes(30);
        string hash = Convert.ToHexString(Hash(value));
        database.Challenges.Add(new() { UserId = user.Id, Purpose = purpose, TokenHash = hash, Destination = destination, CreatedAt = now, ExpiresAt = expires });
        var message = new ConfirmationOutbox()
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Purpose = purpose,
            TokenHash = hash,
            CreatedAt = now,
            ExpiresAt = expires,
            ProtectedPayload = protection.Protect(new(email, user.Id, value, expires, purpose))
        };
        database.ConfirmationOutbox.Add(message);
        MailJournal.Enqueue(database, message, email);
        database.AuditEvents.Add(new() { UserId = user.Id, Event = purpose == "password-reset" ? "password_reset_requested" : "email_change_requested" });
        await database.SaveChangesAsync(token);
    }
    private static byte[] Hash(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));
}

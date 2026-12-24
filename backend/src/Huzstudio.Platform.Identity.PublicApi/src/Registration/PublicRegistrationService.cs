using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Huzstudio.Platform.Identity.PublicApi;

internal sealed class PublicRegistrationService(PublicIdentityDbContext database, UserManager<PublicUser> users,
    ConfirmationProtection protection, TimeProvider clock)
{
    internal async Task<bool> RegisterAsync(string email, string password, ProfileRequest profile, CancellationToken cancellationToken)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        PublicUser user = new() { UserName = email, Email = email };
        try
        {
            IdentityResult result = await users.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                return result.Errors.Any(error => error.Code is "DuplicateEmail" or "DuplicateUserName");
            }
            var personal = new PublicProfile { UserId = user.Id };
            ProfileInput.Apply(personal, profile); database.Profiles.Add(personal);
            database.AuditEvents.Add(new() { UserId = user.Id, Event = "registered" });
            await QueueConfirmationAsync(user, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException
        { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "EmailIndex" or "UserNameIndex" })
        {
            // A concurrent registration won the unique index race. Keep the same generic response.
            return true;
        }
    }

    internal async Task ResendAsync(string email, CancellationToken cancellationToken)
    {
        string? normalized = users.NormalizeEmail(email);
        string? id = await database.Users.AsNoTracking().Where(user => user.NormalizedEmail == normalized)
            .Select(user => user.Id).SingleOrDefaultAsync(cancellationToken);
        if (id is null) { return; }
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        PublicUser? user = await LockUserAsync(id, cancellationToken);
        if (user is null || user.Disabled || user.EmailConfirmed || user.ConfirmationLastSentAt is { } last && clock.GetUtcNow() - last < RegistrationPolicy.ResendInterval)
        {
            return;
        }
        await database.ConfirmationOutbox.Where(row => row.UserId == id && row.DeliveredAt == null).ExecuteDeleteAsync(cancellationToken);
        await QueueConfirmationAsync(user, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    internal async Task<bool> ConfirmAsync(string userId, string token, string password, CancellationToken cancellationToken)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        PublicUser? user = await LockUserAsync(userId, cancellationToken);
        if (user is null || user.Disabled || user.EmailConfirmed || user.ConfirmationExpiresAt is null || user.ConfirmationExpiresAt <= clock.GetUtcNow() ||
            user.ConfirmationTokenHash is null || !CryptographicOperations.FixedTimeEquals(Convert.FromHexString(user.ConfirmationTokenHash), TokenHash(token)))
        {
            return false;
        }
        if (!(await users.ConfirmEmailAsync(user, token)).Succeeded) { return false; }
        // The email owner finalizes the password. A pending account created by someone else
        // must not retain that person's chosen password after the owner confirms it.
        if (!(await users.RemovePasswordAsync(user)).Succeeded || !(await users.AddPasswordAsync(user, password)).Succeeded)
        {
            return false;
        }
        database.AuditEvents.Add(new() { UserId = user.Id, Event = "email_confirmed" });
        user.ConfirmationTokenHash = null;
        user.ConfirmationExpiresAt = null;
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private Task<PublicUser?> LockUserAsync(string id, CancellationToken token) => database.Users
        .FromSqlInterpolated($"SELECT * FROM \"AspNetUsers\" WHERE \"Id\" = {id} FOR UPDATE")
        .SingleOrDefaultAsync(token);

    private async Task QueueConfirmationAsync(PublicUser user, CancellationToken cancellationToken)
    {
        string token = await users.GenerateEmailConfirmationTokenAsync(user);
        DateTimeOffset now = clock.GetUtcNow();
        user.ConfirmationTokenHash = Convert.ToHexString(TokenHash(token));
        user.ConfirmationExpiresAt = now + RegistrationPolicy.TokenLifetime;
        user.ConfirmationLastSentAt = now;
        user.ConcurrencyStamp = Guid.NewGuid().ToString();
        var message = new ConfirmationOutbox
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = user.ConfirmationTokenHash,
            CreatedAt = now,
            ExpiresAt = user.ConfirmationExpiresAt.Value,
            ProtectedPayload = protection.Protect(new(user.Email!, user.Id, token, user.ConfirmationExpiresAt.Value))
        };
        database.ConfirmationOutbox.Add(message);
        MailJournal.Enqueue(database, message, user.Email!);
        await database.SaveChangesAsync(cancellationToken);
    }

    private static byte[] TokenHash(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));
}

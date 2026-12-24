using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.AdminApi;

internal sealed class AdminChallengeService(AdminIdentityDbContext database, UserManager<AdminUser> users, AdminSessionService sessions,
    AdminMessageProtection protection, TimeProvider clock)
{
    internal async Task QueueInvitationAsync(AdminUser user, bool force, CancellationToken token)
    {
        if (user.EmailConfirmed || user.Disabled || !force && !await CanQueueAsync(user.Id, "invitation", token)) { return; }
        string value = await users.GenerateUserTokenAsync(user, AdminSecurityPolicy.TokenProvider, "admin-invitation-v1");
        await QueueAsync(user, "invitation", value, AdminSecurityPolicy.InvitationLifetime, token);
    }
    internal async Task RequestResetAsync(string email, CancellationToken token)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(token); await AdminSecurityLock.AcquireAsync(database, token);
        string? normalized = users.NormalizeEmail(email);
        var user = await database.Users.SingleOrDefaultAsync(user => user.NormalizedEmail == normalized, token);
        if (user is null || !user.EmailConfirmed || user.Disabled || !await CanQueueAsync(user.Id, "password-reset", token)) { return; }
        await QueueAsync(user, "password-reset", await users.GeneratePasswordResetTokenAsync(user), AdminSecurityPolicy.ResetLifetime, token);
        sessions.Audit(user.Id, "administrator", user.Id, "password_reset_requested");
        await database.SaveChangesAsync(token); await transaction.CommitAsync(token);
    }
    internal async Task<bool> CompleteAsync(AdminChallengeRequest request, bool invitation, CancellationToken token)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(token); await AdminSecurityLock.AcquireAsync(database, token);
        string purpose = invitation ? "invitation" : "password-reset";
        var user = await database.Users.SingleOrDefaultAsync(user => user.Id == request.UserId, token);
        var challenge = await database.Challenges.SingleOrDefaultAsync(row => row.UserId == request.UserId && row.Purpose == purpose, token);
        if (user is null || user.Disabled || user.EmailConfirmed == invitation || challenge is null || challenge.ExpiresAt <= clock.GetUtcNow()
            || !CryptographicOperations.FixedTimeEquals(Hash(request.Token!), Convert.FromHexString(challenge.TokenHash))) { return false; }
        if (invitation)
        {
            if (!await users.VerifyUserTokenAsync(user, AdminSecurityPolicy.TokenProvider, "admin-invitation-v1", request.Token!) || await users.HasPasswordAsync(user)
                || !(await users.AddPasswordAsync(user, request.Password!)).Succeeded) { return false; }
            user.EmailConfirmed = true;
        }
        else if (!(await users.ResetPasswordAsync(user, request.Token!, request.Password!)).Succeeded) { return false; }
        user.AccessFailedCount = 0; user.LockoutEnd = null;
        if (!(await users.UpdateSecurityStampAsync(user)).Succeeded) { throw new InvalidOperationException("Admin credential update failed."); }
        await sessions.RevokeAsync(user.Id, token); database.Challenges.Remove(challenge);
        sessions.Audit(user.Id, "administrator", user.Id, invitation ? "invitation_accepted" : "password_reset");
        await database.SaveChangesAsync(token); await transaction.CommitAsync(token); return true;
    }
    internal async Task<bool> ChangePasswordAsync(HttpContext context, AdminPasswordChangeRequest request, CancellationToken token)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(token); await AdminSecurityLock.AcquireAsync(database, token);
        var actor = await sessions.ActorAsync(context); if (actor is null) { return false; }
        var user = await database.Users.SingleOrDefaultAsync(user => user.Id == actor.User.Id, token);
        if (user is null || !user.EmailConfirmed || user.Disabled || !(await users.ChangePasswordAsync(user, request.CurrentPassword!, request.NewPassword!)).Succeeded) { return false; }
        await sessions.RevokeAsync(user.Id, token); await database.Challenges.Where(row => row.UserId == user.Id).ExecuteDeleteAsync(token);
        sessions.Audit(user.Id, "administrator", user.Id, "password_changed"); await database.SaveChangesAsync(token); await transaction.CommitAsync(token); return true;
    }
    private async Task<bool> CanQueueAsync(string id, string purpose, CancellationToken token) => !await database.Challenges.AnyAsync(row => row.UserId == id && row.Purpose == purpose && row.CreatedAt > clock.GetUtcNow().AddSeconds(-60), token);
    private async Task QueueAsync(AdminUser user, string purpose, string value, TimeSpan lifetime, CancellationToken token)
    {
        DateTimeOffset now = clock.GetUtcNow(), expires = now + lifetime; string hash = Convert.ToHexString(Hash(value));
        await database.Challenges.Where(row => row.UserId == user.Id && row.Purpose == purpose).ExecuteDeleteAsync(token);
        await database.Outbox.Where(row => row.UserId == user.Id && row.Purpose == purpose && row.DeliveredAt == null).ExecuteDeleteAsync(token);
        database.Challenges.Add(new() { UserId = user.Id, Purpose = purpose, TokenHash = hash, CreatedAt = now, ExpiresAt = expires });
        database.Outbox.Add(new()
        {
            UserId = user.Id,
            Purpose = purpose,
            TokenHash = hash,
            CreatedAt = now,
            ExpiresAt = expires,
            ProtectedPayload = protection.Protect(new(user.Email!, user.Id, value, purpose, expires))
        });
        await database.SaveChangesAsync(token);
    }
    private static byte[] Hash(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));
}

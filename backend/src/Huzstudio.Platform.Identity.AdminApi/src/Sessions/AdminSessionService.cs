using Huzstudio.Platform.Identity.Hosting;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.AdminApi;

internal sealed class AdminSessionService(AdminIdentityDbContext database, UserManager<AdminUser> users, TimeProvider clock, IdentityMfaVault<AdminUser> mfa)
{
    internal async Task<AdminSession?> LoginAsync(string email, string password, CancellationToken token, string? twoFactorCode = null, string? recoveryCode = null)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(token); await AdminSecurityLock.AcquireAsync(database, token);
        string? normalized = users.NormalizeEmail(email);
        var user = await database.Users.SingleOrDefaultAsync(user => user.NormalizedEmail == normalized, token);
        if (user is null) { AdminPasswordWork.RejectUnknown(password); return null; }
        if (!user.EmailConfirmed || user.Disabled || await users.IsLockedOutAsync(user)) { return null; }
        if (!await users.CheckPasswordAsync(user, password) || user.TwoFactorEnabled && !await mfa.VerifyAsync(user, twoFactorCode, recoveryCode))
        {
            await users.AccessFailedAsync(user); Audit(user.Id, "administrator", user.Id, "login_failed", "denied");
            await database.SaveChangesAsync(token); await transaction.CommitAsync(token); return null;
        }
        await users.ResetAccessFailedCountAsync(user);
        DateTimeOffset now = clock.GetUtcNow();
        var session = new AdminSession { Id = Guid.NewGuid(), UserId = user.Id, SecurityStamp = user.SecurityStamp!, CreatedAt = now, LastSeenAt = now, ExpiresAt = now + AdminSecurityPolicy.SessionLifetime };
        var oldest = await database.Sessions.Where(row => row.UserId == user.Id && row.RevokedAt == null).OrderByDescending(row => row.CreatedAt).Skip(9).Select(row => row.Id).ToArrayAsync(token);
        if (oldest.Length > 0) { await database.Sessions.Where(row => oldest.Contains(row.Id)).ExecuteUpdateAsync(set => set.SetProperty(row => row.RevokedAt, now), token); }
        database.Sessions.Add(session); Audit(user.Id, "session", session.Id.ToString(), "login_succeeded");
        await database.SaveChangesAsync(token); await transaction.CommitAsync(token); return session;
    }
    internal async Task<AdminActor?> ValidateAsync(ClaimsPrincipal principal, bool touch, CancellationToken token)
    {
        string? id = principal.FindFirstValue(ClaimTypes.NameIdentifier), stamp = principal.FindFirstValue(AdminSecurityPolicy.StampClaim);
        if (!Guid.TryParse(principal.FindFirstValue(AdminSecurityPolicy.SessionClaim), out var sessionId)) { return null; }
        DateTimeOffset now = clock.GetUtcNow();
        var session = await database.Sessions.AsNoTracking().SingleOrDefaultAsync(row => row.Id == sessionId && row.UserId == id && row.SecurityStamp == stamp
            && row.RevokedAt == null && row.ExpiresAt > now && row.LastSeenAt > now - AdminSecurityPolicy.IdleTimeout, token);
        var user = session is null ? null : await database.Users.AsNoTracking().SingleOrDefaultAsync(user => user.Id == id && user.EmailConfirmed && !user.Disabled && user.SecurityStamp == stamp, token);
        if (user is null) { return null; }
        if (touch)
        {
            int count = await database.Sessions.Where(row => row.Id == sessionId && row.RevokedAt == null && row.ExpiresAt > now && row.LastSeenAt > now - AdminSecurityPolicy.IdleTimeout)
                .ExecuteUpdateAsync(set => set.SetProperty(row => row.LastSeenAt, now), token);
            if (count == 0) { return null; }
        }
        bool root = await database.Bootstrap.AnyAsync(row => row.RootUserId == id, token);
        return new(user, sessionId, root, root ? new(AdminPermissions.All, StringComparer.Ordinal) : await PermissionsAsync(user.Id, token), session!.ElevatedUntil);
    }
    internal async Task<AdminActor?> ActorAsync(HttpContext context)
    {
        if (context.Request.Headers.ContainsKey("Authorization")) { return null; }
        var authenticated = await context.AuthenticateAsync(AdminSecurityPolicy.Scheme);
        return authenticated.Succeeded && authenticated.Principal is not null ? await ValidateAsync(authenticated.Principal, false, context.RequestAborted) : null;
    }
    internal async Task<HashSet<string>> PermissionsAsync(string userId, CancellationToken token) => (await database.RoleClaims.AsNoTracking()
        .Where(claim => claim.ClaimType == AdminPermissions.ClaimType && database.UserRoles.Any(role => role.UserId == userId && role.RoleId == claim.RoleId))
        .Select(claim => claim.ClaimValue!).ToArrayAsync(token)).Where(AdminPermissions.All.Contains).ToHashSet(StringComparer.Ordinal);
    internal bool Elevated(AdminActor actor) => actor.ElevatedUntil is { } until && until > clock.GetUtcNow();
    internal Task RevokeAsync(string userId, CancellationToken token) => database.Sessions.Where(row => row.UserId == userId && row.RevokedAt == null)
        .ExecuteUpdateAsync(set => set.SetProperty(row => row.RevokedAt, clock.GetUtcNow()), token);
    internal void Audit(string? actor, string kind, string? target, string action, string outcome = "success") => database.Audit.Add(new()
    { ActorId = actor, TargetType = kind, TargetId = target, Event = action, Outcome = outcome, OccurredAt = clock.GetUtcNow() });
    internal static ClaimsPrincipal Principal(AdminSession session) => new(new ClaimsIdentity([
        new Claim(ClaimTypes.NameIdentifier, session.UserId), new Claim(AdminSecurityPolicy.SessionClaim, session.Id.ToString()),
        new Claim(AdminSecurityPolicy.StampClaim, session.SecurityStamp)], AdminSecurityPolicy.Scheme));
}

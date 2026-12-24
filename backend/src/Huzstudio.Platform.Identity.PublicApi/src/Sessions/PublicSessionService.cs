using Huzstudio.Platform.Identity.Hosting;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OpenIddict.Abstractions;
using OpenIddict.Validation.AspNetCore;

namespace Huzstudio.Platform.Identity.PublicApi;

internal sealed class PublicSessionService(PublicIdentityDbContext database, UserManager<PublicUser> users, TimeProvider clock, IOpenIddictTokenManager tokens, IOpenIddictAuthorizationManager authorizations, IdentityMfaVault<PublicUser> mfa)
{
    internal async Task<PublicLoginResult?> LoginAsync(string email, string password, CancellationToken token, string? twoFactorCode = null, string? recoveryCode = null)
    {
        string? normalized = users.NormalizeEmail(email);
        await using var transaction = await database.Database.BeginTransactionAsync(token);
        var user = await database.Users.FromSqlInterpolated($"SELECT * FROM \"AspNetUsers\" WHERE \"NormalizedEmail\" = {normalized} FOR UPDATE")
            .SingleOrDefaultAsync(token);
        if (user is null)
        {
            // Perform equivalent password work even for unknown identities.
            _ = users.PasswordHasher.VerifyHashedPassword(new PublicUser(), DummyPassword.Hash, password);
            return null;
        }
        DateTimeOffset now = clock.GetUtcNow();
        if (!user.EmailConfirmed || user.Disabled || user.DeletionScheduledAt <= now || await users.IsLockedOutAsync(user)) { return null; }
        bool passwordValid = await users.CheckPasswordAsync(user, password);
        if (passwordValid && user.TwoFactorEnabled && string.IsNullOrEmpty(twoFactorCode) && string.IsNullOrEmpty(recoveryCode))
        {
            // Credentials are valid, but no authenticated session exists until the second factor succeeds.
            return new PublicLoginResult(null);
        }
        if (!passwordValid || user.TwoFactorEnabled && !await mfa.VerifyAsync(user, twoFactorCode, recoveryCode))
        {
            await users.AccessFailedAsync(user);
            database.AuditEvents.Add(new() { UserId = user.Id, Event = "login_failed" });
            await database.SaveChangesAsync(token); await transaction.CommitAsync(token); return null;
        }
        now = clock.GetUtcNow();
        if (user.DeletionScheduledAt <= now) { return null; }
        if (user.FrozenAt is not null || user.DeletionRequestedAt is not null)
        {
            database.AuditEvents.Add(new() { UserId = user.Id, Event = user.FrozenAt is not null ? "account_reactivated" : "account_deletion_cancelled" });
            user.FrozenAt = null; user.DeletionRequestedAt = null; user.DeletionScheduledAt = null;
        }
        await users.ResetAccessFailedCountAsync(user);
        var session = new PublicSession { Id = Guid.NewGuid(), UserId = user.Id, SecurityStamp = user.SecurityStamp!, CreatedAt = now, ExpiresAt = now + PublicAuthPolicy.RefreshLifetime };
        var oldest = await database.Sessions.Where(row => row.UserId == user.Id && row.RevokedAt == null && row.ExpiresAt > now)
            .OrderByDescending(row => row.CreatedAt).Skip(19).Select(row => row.Id).ToArrayAsync(token);
        if (oldest.Length > 0) { await database.Sessions.Where(row => oldest.Contains(row.Id)).ExecuteUpdateAsync(set => set.SetProperty(row => row.RevokedAt, now), token); }
        database.Sessions.Add(session);
        database.AuditEvents.Add(new() { UserId = user.Id, Event = "login_succeeded" });
        await database.SaveChangesAsync(token); await transaction.CommitAsync(token);
        return new PublicLoginResult(session);
    }
    internal async Task<PublicUser?> CallerAsync(HttpContext context, string requiredScope = "huzstudio.profile", bool cookieOnly = false, string? requiredAudience = null)
    {
        bool bearer = !cookieOnly && context.Request.Headers.ContainsKey("Authorization");
        var result = await context.AuthenticateAsync(bearer ? OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme : PublicAuthPolicy.CookieScheme);
        if (!result.Succeeded || result.Principal is null) { return null; }
        var principal = result.Principal;
        string? id = principal.FindFirstValue(bearer ? OpenIddictConstants.Claims.Subject : ClaimTypes.NameIdentifier);
        if (bearer && (!principal.GetAudiences().Contains(requiredAudience ?? PublicAuthPolicy.Audience) || !principal.HasScope(requiredScope))) { return null; }
        if (!Guid.TryParse(principal.FindFirstValue(PublicAuthPolicy.SessionClaim), out var sessionId)) { return null; }
        string? stamp = principal.FindFirstValue(PublicAuthPolicy.StampClaim);
        var user = await database.Users.SingleOrDefaultAsync(user => user.Id == id, context.RequestAborted);
        return user is not null && user.EmailConfirmed && !user.Disabled && user.FrozenAt == null && user.DeletionRequestedAt == null && user.SecurityStamp == stamp
            && await database.Sessions.AnyAsync(row => row.Id == sessionId && row.UserId == id && row.SecurityStamp == stamp && row.RevokedAt == null && row.ExpiresAt > clock.GetUtcNow(), context.RequestAborted) ? user : null;
    }
    internal async Task RevokeAllAsync(PublicUser user, CancellationToken token)
    {
        await database.Users.FromSqlInterpolated($"SELECT * FROM \"AspNetUsers\" WHERE \"Id\" = {user.Id} FOR UPDATE").SingleAsync(token);
        await database.Entry(user).ReloadAsync(token);
        if (!(await users.UpdateSecurityStampAsync(user)).Succeeded) { throw new InvalidOperationException("Account revocation did not complete."); }
        await tokens.RevokeBySubjectAsync(user.Id, token);
        await authorizations.RevokeBySubjectAsync(user.Id, token);
        await database.Sessions.Where(row => row.UserId == user.Id && row.RevokedAt == null).ExecuteUpdateAsync(set => set.SetProperty(row => row.RevokedAt, clock.GetUtcNow()), token);
    }
    internal static ClaimsPrincipal CookiePrincipal(PublicSession session) => new(new ClaimsIdentity([
        new Claim(ClaimTypes.NameIdentifier, session.UserId), new Claim(PublicAuthPolicy.SessionClaim, session.Id.ToString()),
        new Claim(PublicAuthPolicy.StampClaim, session.SecurityStamp)], PublicAuthPolicy.CookieScheme));
}

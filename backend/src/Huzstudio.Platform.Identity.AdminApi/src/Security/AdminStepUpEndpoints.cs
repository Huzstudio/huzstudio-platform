using Huzstudio.Platform.Identity.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.AdminApi;

internal static class AdminStepUpEndpoints
{
    internal static void MapAdminStepUp(this WebApplication app)
    {
        var group = app.MapGroup("/admin-auth/v1/step-up").RequireAuthorization().AddEndpointFilter<AdminCsrfFilter>();
        group.MapGet("/", async (HttpContext context, AdminSessionService sessions) =>
        {
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            bool elevated = sessions.Elevated(actor);
            return Results.Ok(new { elevated, elevatedUntil = elevated ? actor.ElevatedUntil : null, mfaRequired = actor.User.TwoFactorEnabled });
        });
        group.MapPost("/", async (AdminStepUpRequest request, HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, UserManager<AdminUser> users, IdentityMfaVault<AdminUser> vault, TimeProvider clock) =>
        {
            if (!AdminInput.Password(request.CurrentPassword) || request.Code?.Length > 16 || request.RecoveryCode?.Length > 64) { return AdminResults.Invalid("$"); }
            var token = context.RequestAborted;
            await using var transaction = await database.Database.BeginTransactionAsync(token); await AdminSecurityLock.AcquireAsync(database, token);
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            string userId = actor.User.Id;
            var user = await database.Users.SingleOrDefaultAsync(row => row.Id == userId, token);
            if (user is null || user.Disabled || !user.EmailConfirmed || await users.IsLockedOutAsync(user)) { return Results.Unauthorized(); }
            bool valid = await users.CheckPasswordAsync(user, request.CurrentPassword!) && (!user.TwoFactorEnabled || await vault.VerifyAsync(user, request.Code, request.RecoveryCode));
            if (!valid)
            {
                await users.AccessFailedAsync(user); sessions.Audit(user.Id, "administrator", user.Id, "step_up_failed", "denied");
                await database.SaveChangesAsync(token); await transaction.CommitAsync(token); return AdminResults.Invalid("$");
            }
            await users.ResetAccessFailedCountAsync(user);
            var until = clock.GetUtcNow() + AdminStepUp.Window;
            await database.Sessions.Where(row => row.Id == actor.SessionId && row.UserId == userId && row.RevokedAt == null).ExecuteUpdateAsync(set => set.SetProperty(row => row.ElevatedUntil, until), token);
            sessions.Audit(user.Id, "session", actor.SessionId.ToString(), "step_up_succeeded");
            await database.SaveChangesAsync(token); await transaction.CommitAsync(token);
            return Results.Ok(new { elevated = true, elevatedUntil = until });
        });
    }
}

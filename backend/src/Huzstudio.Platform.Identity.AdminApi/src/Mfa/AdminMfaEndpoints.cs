using Huzstudio.Platform.Identity.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.AdminApi;

internal static class AdminMfaEndpoints
{
    internal static void MapAdminMfa(this WebApplication app)
    {
        var group = app.MapGroup("/admin-auth/v1/mfa");
        group.MapGet("/", async (HttpContext context, AdminSessionService sessions, IdentityMfaVault<AdminUser> vault) =>
        {
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            string userId = actor.User.Id;
            var user = await context.RequestServices.GetRequiredService<UserManager<AdminUser>>().FindByIdAsync(userId);
            return user is null ? Results.Unauthorized() : Results.Ok(await vault.StatusAsync(user));
        });
        foreach (string operation in new[] { "setup", "enable", "disable", "recovery-codes" })
        {
            string action = operation;
            var endpoint = group.MapPost("/" + action, async (MfaProofRequest request, HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, UserManager<AdminUser> users, IdentityMfaVault<AdminUser> vault) =>
            {

                if (request.CurrentPassword is not { Length: >= 15 and <= 128 }) { return Results.BadRequest(); }
                var token = context.RequestAborted;
                await using var transaction = await database.Database.BeginTransactionAsync(token); await AdminSecurityLock.AcquireAsync(database, token);
                var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
                string userId = actor.User.Id;
                var user = await database.Users.SingleOrDefaultAsync(row => row.Id == userId, token);
                if (user is null || user.Disabled || !user.EmailConfirmed || await users.IsLockedOutAsync(user)) { return Results.Unauthorized(); }
                bool valid = await users.CheckPasswordAsync(user, request.CurrentPassword);
                if (valid && action != "setup") { valid = await vault.VerifyAsync(user, request.Code, request.RecoveryCode, setup: action == "enable"); }
                if (!valid)
                {
                    await users.AccessFailedAsync(user); sessions.Audit(user.Id, "administrator", user.Id, "mfa_proof_failed", "denied");
                    await database.SaveChangesAsync(token); await transaction.CommitAsync(token); return Results.BadRequest();
                }
                IResult result;
                if (action == "setup")
                {
                    var setup = await vault.SetupAsync(user, "Huzstudio Admin");
                    if (setup is null) { return Results.Conflict(); }
                    result = Results.Ok(setup);
                }
                else if (action == "disable") { await vault.RemoveAsync(user); result = Results.NoContent(); }
                else
                {
                    if (action == "enable" && !(await users.SetTwoFactorEnabledAsync(user, true)).Succeeded) { throw new InvalidOperationException("MFA activation failed."); }
                    result = Results.Ok(await vault.GenerateCodesAsync(user));
                }
                if (action != "setup") { await sessions.RevokeAsync(user.Id, token); }
                sessions.Audit(user.Id, "administrator", user.Id, "mfa_" + action);
                await database.SaveChangesAsync(token); await transaction.CommitAsync(token); return result;
            });
            endpoint.RequireAuthorization().AddEndpointFilter<AdminCsrfFilter>();
        }
    }
}

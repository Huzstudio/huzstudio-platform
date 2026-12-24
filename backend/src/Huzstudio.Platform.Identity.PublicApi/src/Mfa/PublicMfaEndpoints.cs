using Huzstudio.Platform.Identity.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.PublicApi;

internal static class PublicMfaEndpoints
{
    internal static void MapPublicMfa(this WebApplication app)
    {
        var group = app.MapGroup("/auth/v1/mfa");
        group.MapGet("/", async (HttpContext context, PublicSessionService sessions, IdentityMfaVault<PublicUser> vault) =>
        {
            var caller = await sessions.CallerAsync(context, "huzstudio.account"); if (caller is null) { return Results.Unauthorized(); }
            string userId = caller.Id;
            var user = await context.RequestServices.GetRequiredService<UserManager<PublicUser>>().FindByIdAsync(userId);
            return user is null ? Results.Unauthorized() : Results.Ok(await vault.StatusAsync(user));
        });
        foreach (string operation in new[] { "setup", "enable", "disable", "recovery-codes" })
        {
            string action = operation;
            var endpoint = group.MapPost("/" + action, async (MfaProofRequest request, HttpContext context, PublicSessionService sessions, PublicIdentityDbContext database, UserManager<PublicUser> users, IdentityMfaVault<PublicUser> vault) =>
            {
                if (!context.Request.Headers.ContainsKey("Authorization"))
                {
                    try { await context.RequestServices.GetRequiredService<Microsoft.AspNetCore.Antiforgery.IAntiforgery>().ValidateRequestAsync(context); } catch (Microsoft.AspNetCore.Antiforgery.AntiforgeryValidationException) { return Results.BadRequest(); }
                }
                if (request.CurrentPassword is not { Length: >= 15 and <= 128 }) { return Results.BadRequest(); }
                var token = context.RequestAborted;
                await using var transaction = await database.Database.BeginTransactionAsync(token);
                var caller = await sessions.CallerAsync(context, "huzstudio.account"); if (caller is null) { return Results.Unauthorized(); }
                string userId = caller.Id;
                var user = await database.Users.FromSqlInterpolated($"SELECT * FROM \"AspNetUsers\" WHERE \"Id\" = {userId} FOR UPDATE").SingleOrDefaultAsync(token);
                if (user is not null) { await database.Entry(user).ReloadAsync(token); }
                if (await sessions.CallerAsync(context, "huzstudio.account") is null) { return Results.Unauthorized(); }
                if (user is null || user.Disabled || !user.EmailConfirmed || await users.IsLockedOutAsync(user)) { return Results.Unauthorized(); }
                bool valid = await users.CheckPasswordAsync(user, request.CurrentPassword);
                if (valid && action != "setup") { valid = await vault.VerifyAsync(user, request.Code, request.RecoveryCode, setup: action == "enable"); }
                if (!valid)
                {
                    await users.AccessFailedAsync(user); database.AuditEvents.Add(new() { UserId = user.Id, Event = "mfa_proof_failed" });
                    await database.SaveChangesAsync(token); await transaction.CommitAsync(token); return Results.BadRequest();
                }
                IResult result;
                if (action == "setup")
                {
                    var setup = await vault.SetupAsync(user, "Huzstudio Public");
                    if (setup is null) { return Results.Conflict(); }
                    result = Results.Ok(setup);
                }
                else if (action == "disable") { await vault.RemoveAsync(user); result = Results.NoContent(); }
                else
                {
                    if (action == "enable" && !(await users.SetTwoFactorEnabledAsync(user, true)).Succeeded) { throw new InvalidOperationException("MFA activation failed."); }
                    result = Results.Ok(await vault.GenerateCodesAsync(user));
                }
                if (action != "setup") { await sessions.RevokeAllAsync(user, token); }
                database.AuditEvents.Add(new() { UserId = user.Id, Event = "mfa_" + action });
                await database.SaveChangesAsync(token); await transaction.CommitAsync(token); return result;
            });

        }
    }
}

using Huzstudio.AspNetCore;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.AdminApi;

internal static class AdminAuthEndpoints
{
    internal static void MapAdminAuthentication(this WebApplication app)
    {
        app.UseMiddleware<AdminRequestGuardMiddleware>(); app.UseAuthentication(); app.UseAuthorization();
        if (app.Environment.IsDevelopment()) { app.MapOpenApi(); }
        var group = app.MapGroup("/admin-auth/v1");
        group.MapGet("/challenge", (HttpContext context) => context.RequestServices.HuzstudioTurnstileConfiguration()).AllowAnonymous();
        group.MapGet("/csrf", (HttpContext context, IAntiforgery antiforgery) => Results.Ok(new AdminCsrfResponse(antiforgery.GetAndStoreTokens(context).RequestToken)))
            .AllowAnonymous().Produces<AdminCsrfResponse>();
        group.MapPost("/sessions", async (AdminLoginRequest request, HttpContext context, AdminSessionService sessions) =>
        {
            if (!AdminInput.Email(request.Email) || !AdminInput.Password(request.Password)) { return AdminResults.Invalid("$"); }
            var session = await sessions.LoginAsync(request.Email!.Trim(), request.Password!, context.RequestAborted, request.TwoFactorCode, request.RecoveryCode);
            if (session is null) { return Results.Unauthorized(); }
            await context.SignInAsync(AdminSecurityPolicy.Scheme, AdminSessionService.Principal(session), new AuthenticationProperties
            { IssuedUtc = DateTimeOffset.UtcNow, ExpiresUtc = session.ExpiresAt, IsPersistent = false, AllowRefresh = false }); return Results.NoContent();
        }).RequireHuzstudioTurnstile("admin_login").AllowAnonymous().AddEndpointFilter<AdminCsrfFilter>().Produces(204).ProducesProblem(400).ProducesProblem(401).ProducesProblem(429);
        group.MapPost("/invitations/accept", async (AdminChallengeRequest request, AdminChallengeService challenges, CancellationToken token) =>
        {
            if (!AdminInput.Challenge(request.UserId, request.Token) || !AdminInput.Password(request.Password)) { return AdminResults.Invalid("$"); }
            return await challenges.CompleteAsync(request, true, token) ? Results.NoContent() : AdminResults.Invalid("$");
        }).RequireHuzstudioTurnstile("admin_invitation_accept").AllowAnonymous().Produces(204).ProducesProblem(400);
        group.MapPost("/password-resets", async (AdminPasswordResetRequest request, AdminChallengeService challenges, CancellationToken token) =>
        {
            if (!AdminInput.Email(request.Email)) { return AdminResults.Invalid("email"); }
            await challenges.RequestResetAsync(request.Email!.Trim(), token); return Results.StatusCode(202);
        }).RequireHuzstudioTurnstile("admin_password_reset").AllowAnonymous().Produces(202).ProducesProblem(400);
        group.MapPost("/password-resets/complete", async (AdminChallengeRequest request, AdminChallengeService challenges, CancellationToken token) =>
        {
            if (!AdminInput.Challenge(request.UserId, request.Token) || !AdminInput.Password(request.Password)) { return AdminResults.Invalid("$"); }
            return await challenges.CompleteAsync(request, false, token) ? Results.NoContent() : AdminResults.Invalid("$");
        }).RequireHuzstudioTurnstile("admin_password_complete").AllowAnonymous().Produces(204).ProducesProblem(400);
        var self = app.MapGroup("/admin-auth/v1").RequireAuthorization().AddEndpointFilter<AdminCsrfFilter>();
        self.MapGet("/me", async (HttpContext context, AdminSessionService sessions, AdminQueryService queries) =>
        {
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            return Results.Ok(new AdminMeResponse((await queries.AdministratorAsync(actor.User.Id, context.RequestAborted))!, actor.Permissions.Order().ToArray(), actor.SessionId));
        }).Produces<AdminMeResponse>().ProducesProblem(401);
        self.MapGet("/sessions", async (HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database) =>
        {
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            DateTimeOffset now = DateTimeOffset.UtcNow;
            return Results.Ok(await database.Sessions.AsNoTracking().Where(row => row.UserId == actor.User.Id && row.RevokedAt == null && row.ExpiresAt > now && row.LastSeenAt > now - AdminSecurityPolicy.IdleTimeout)
                .OrderByDescending(row => row.CreatedAt).Take(10).Select(row => new AdminSessionSummary(row.Id, row.CreatedAt, row.LastSeenAt, row.ExpiresAt)).ToArrayAsync(context.RequestAborted));
        }).Produces<AdminSessionSummary[]>().ProducesProblem(401);
        self.MapDelete("/sessions", async (HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database) =>
        {
            await using var transaction = await database.Database.BeginTransactionAsync(context.RequestAborted); await AdminSecurityLock.AcquireAsync(database, context.RequestAborted);
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            await sessions.RevokeAsync(actor.User.Id, context.RequestAborted); sessions.Audit(actor.User.Id, "administrator", actor.User.Id, "all_sessions_revoked");
            await database.SaveChangesAsync(context.RequestAborted); await transaction.CommitAsync(context.RequestAborted);
            await context.SignOutAsync(AdminSecurityPolicy.Scheme); return Results.NoContent();
        }).Produces(204).ProducesProblem(400).ProducesProblem(401);
        self.MapDelete("/sessions/{id:guid}", async (Guid id, HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database) =>
        {
            await using var transaction = await database.Database.BeginTransactionAsync(context.RequestAborted); await AdminSecurityLock.AcquireAsync(database, context.RequestAborted);
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            int count = await database.Sessions.Where(row => row.Id == id && row.UserId == actor.User.Id && row.RevokedAt == null).ExecuteUpdateAsync(set => set.SetProperty(row => row.RevokedAt, DateTimeOffset.UtcNow), context.RequestAborted);
            if (count == 0) { return Results.NotFound(); }
            sessions.Audit(actor.User.Id, "session", id.ToString(), "session_revoked");
            await database.SaveChangesAsync(context.RequestAborted); await transaction.CommitAsync(context.RequestAborted);
            if (id == actor.SessionId) { await context.SignOutAsync(AdminSecurityPolicy.Scheme); }
            return Results.NoContent();
        }).Produces(204).ProducesProblem(400).ProducesProblem(401).ProducesProblem(404);
        self.MapPost("/password-changes", async (AdminPasswordChangeRequest request, HttpContext context, AdminChallengeService challenges) =>
        {
            if (!AdminInput.Password(request.CurrentPassword) || !AdminInput.Password(request.NewPassword)) { return AdminResults.Invalid("$"); }
            return await challenges.ChangePasswordAsync(context, request, context.RequestAborted) ? Results.NoContent() : AdminResults.Invalid("$");
        }).Produces(204).ProducesProblem(400).ProducesProblem(401);
    }
}

using System.Security.Claims;
using Huzstudio.Platform.Media;
using Huzstudio.AspNetCore;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.PublicApi;

internal static class PublicAccountEndpoints
{
    internal static void MapPublicAccounts(this WebApplication app)
    {
        app.UseAuthentication(); app.UseAuthorization();
        if (app.Environment.IsDevelopment()) { app.MapOpenApi(); }
        var group = app.MapGroup("/auth/v1");
        group.MapGet("/challenge", (HttpContext context) => context.RequestServices.HuzstudioTurnstileConfiguration()).AllowAnonymous();
        group.MapGet("/csrf", (HttpContext context, IAntiforgery antiforgery) =>
        {
            var tokens = antiforgery.GetAndStoreTokens(context);
            return Results.Ok(new CsrfResponse(tokens.RequestToken));
        }).Produces<CsrfResponse>(200);
        group.MapPost("/sessions", async (LoginRequest request, HttpContext context, PublicSessionService sessions) =>
        {
            if (!await CsrfAsync(context, force: true)) { return Results.StatusCode(400); }
            if (!RegistrationInput.Email(request.Email) || string.IsNullOrEmpty(request.Password) || request.Password.Length > 128) { return Invalid("$"); }
            var login = await sessions.LoginAsync(request.Email!.Trim(), request.Password!, context.RequestAborted, request.TwoFactorCode, request.RecoveryCode);
            if (login is null) { return Results.Unauthorized(); }
            if (login.Session is null) { return Results.Conflict(new { code = "two_factor_required" }); }
            var session = login.Session;
            await context.SignInAsync(PublicAuthPolicy.CookieScheme, PublicSessionService.CookiePrincipal(session), new AuthenticationProperties
            { IssuedUtc = DateTimeOffset.UtcNow, ExpiresUtc = DateTimeOffset.UtcNow + PublicAuthPolicy.SessionLifetime, IsPersistent = false, AllowRefresh = false });
            return Results.NoContent();
        }).RequireHuzstudioTurnstile("public_login").Produces(204).ProducesProblem(400).ProducesProblem(401).Produces(409).ProducesProblem(429);
        group.MapGet("/sessions", async (HttpContext context, PublicSessionService sessions, PublicIdentityDbContext database) =>
        {
            var user = await sessions.CallerAsync(context, "huzstudio.account"); if (user is null) { return Results.Unauthorized(); }
            return Results.Ok(await database.Sessions.AsNoTracking().Where(row => row.UserId == user.Id && row.RevokedAt == null && row.ExpiresAt > DateTimeOffset.UtcNow)
                .OrderByDescending(row => row.CreatedAt).Take(100).Select(row => new PublicSessionSummary(row.Id, row.CreatedAt, row.ExpiresAt)).ToArrayAsync(context.RequestAborted));
        }).Produces<PublicSessionSummary[]>(200).ProducesProblem(401);
        group.MapDelete("/sessions", async (HttpContext context, PublicSessionService sessions, PublicIdentityDbContext database) =>
        {
            var user = await sessions.CallerAsync(context, "huzstudio.account"); if (user is null) { return Results.Unauthorized(); }
            if (!await CsrfAsync(context)) { return Results.StatusCode(400); }
            await using var transaction = await database.Database.BeginTransactionAsync(context.RequestAborted);
            await sessions.RevokeAllAsync(user, context.RequestAborted);
            database.AuditEvents.Add(new() { UserId = user.Id, Event = "all_sessions_revoked" });
            await database.SaveChangesAsync(context.RequestAborted); await transaction.CommitAsync(context.RequestAborted);
            await context.SignOutAsync(PublicAuthPolicy.CookieScheme); return Results.NoContent();
        }).Produces(204).ProducesProblem(400).ProducesProblem(401).ProducesProblem(429);
        group.MapDelete("/sessions/current", async (HttpContext context, PublicSessionService sessions, PublicIdentityDbContext database) =>
        {
            bool bearer = context.Request.Headers.ContainsKey("Authorization");
            var user = await sessions.CallerAsync(context, "huzstudio.account");
            if (user is null && bearer)
            {
                user = await sessions.CallerAsync(context, DineIdentityPolicy.Scope, requiredAudience: DineIdentityPolicy.Audience);
            }
            if (user is null) { return Results.Unauthorized(); }
            if (!await CsrfAsync(context)) { return Results.StatusCode(400); }
            var authenticated = await context.AuthenticateAsync(context.Request.Headers.ContainsKey("Authorization") ? OpenIddict.Validation.AspNetCore.OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme : PublicAuthPolicy.CookieScheme);
            if (!Guid.TryParse(authenticated.Principal?.FindFirstValue(PublicAuthPolicy.SessionClaim), out var id)) { return Results.Unauthorized(); }
            await using var transaction = await database.Database.BeginTransactionAsync(context.RequestAborted);
            await database.Sessions.Where(row => row.Id == id && row.UserId == user.Id && row.RevokedAt == null)
                .ExecuteUpdateAsync(set => set.SetProperty(row => row.RevokedAt, DateTimeOffset.UtcNow), context.RequestAborted);
            database.AuditEvents.Add(new() { UserId = user.Id, Event = "session_signed_out" });
            await database.SaveChangesAsync(context.RequestAborted);
            await transaction.CommitAsync(context.RequestAborted);
            await context.SignOutAsync(PublicAuthPolicy.CookieScheme);
            return Results.NoContent();
        }).Produces(204).ProducesProblem(400).ProducesProblem(401);
        group.MapDelete("/sessions/{id:guid}", async (Guid id, HttpContext context, PublicSessionService sessions, PublicIdentityDbContext database) =>
        {
            var user = await sessions.CallerAsync(context, "huzstudio.account"); if (user is null) { return Results.Unauthorized(); }
            if (!await CsrfAsync(context)) { return Results.StatusCode(400); }
            await using var transaction = await database.Database.BeginTransactionAsync(context.RequestAborted);
            int count = await database.Sessions.Where(row => row.Id == id && row.UserId == user.Id && row.RevokedAt == null)
                .ExecuteUpdateAsync(set => set.SetProperty(row => row.RevokedAt, DateTimeOffset.UtcNow), context.RequestAborted);
            if (count == 0) { return Results.NotFound(); }
            database.AuditEvents.Add(new() { UserId = user.Id, Event = "session_revoked" });
            await database.SaveChangesAsync(context.RequestAborted); await transaction.CommitAsync(context.RequestAborted);
            return Results.NoContent();
        }).Produces(204).ProducesProblem(400).ProducesProblem(401).ProducesProblem(404).ProducesProblem(429);
        group.MapPost("/password-resets", async (PasswordResetRequest request, HttpContext context, AccountRecoveryService recovery) =>
        {
            if (!RegistrationInput.Email(request.Email)) { return Invalid("email"); }
            await recovery.RequestResetAsync(request.Email!.Trim(), context.RequestAborted); return Results.StatusCode(202);
        }).RequireHuzstudioTurnstile("public_password_reset").Produces(202).ProducesProblem(400).ProducesProblem(429);
        group.MapPost("/password-resets/complete", async (CompletePasswordResetRequest request, HttpContext context, AccountRecoveryService recovery) =>
        {
            if (!Challenge(request.UserId, request.Token) || !RegistrationInput.Password(request.Password)) { return Invalid("$"); }
            return await recovery.ResetAsync(request, context.RequestAborted) ? Results.NoContent() : Invalid("$");
        }).RequireHuzstudioTurnstile("public_password_complete").Produces(204).ProducesProblem(400).ProducesProblem(429);
        group.MapPost("/password-changes", async (ChangePasswordRequest request, HttpContext context, PublicSessionService sessions, AccountRecoveryService recovery) =>
        {
            var user = await sessions.CallerAsync(context, "huzstudio.account"); if (user is null) { return Results.Unauthorized(); }
            if (!await CsrfAsync(context)) { return Results.StatusCode(400); }
            if (!RegistrationInput.Password(request.CurrentPassword) || !RegistrationInput.Password(request.NewPassword)) { return Invalid("$"); }
            return await recovery.ChangePasswordAsync(user.Id, request, context.RequestAborted) ? Results.NoContent() : Invalid("$");
        }).Produces(204).ProducesProblem(400).ProducesProblem(401).ProducesProblem(429);
        group.MapPost("/email-changes", async (ChangeEmailRequest request, HttpContext context, PublicSessionService sessions, AccountRecoveryService recovery) =>
        {
            var user = await sessions.CallerAsync(context, "huzstudio.account"); if (user is null) { return Results.Unauthorized(); }
            if (!await CsrfAsync(context)) { return Results.StatusCode(400); }
            if (!RegistrationInput.Email(request.Email) || !RegistrationInput.Password(request.Password)) { return Invalid("$"); }
            return await recovery.RequestEmailChangeAsync(user.Id, request, context.RequestAborted) ? Results.StatusCode(202) : Invalid("$");
        }).Produces(202).ProducesProblem(400).ProducesProblem(401).ProducesProblem(429);
        group.MapPost("/email-changes/complete", async (CompleteEmailChangeRequest request, HttpContext context, AccountRecoveryService recovery) =>
        {
            if (!Challenge(request.UserId, request.Token)) { return Invalid("$"); }
            return await recovery.CompleteEmailChangeAsync(request, context.RequestAborted) ? Results.NoContent() : Invalid("$");
        }).Produces(204).ProducesProblem(400).ProducesProblem(429);
        group.MapGet("/profile", async (HttpContext context, PublicSessionService sessions, PublicProfileService profile) =>
        {
            var user = await sessions.CallerAsync(context); return user is null ? Results.Unauthorized() : await profile.ReadAsync(user, context);
        }).Produces<PublicProfileResponse>(200).ProducesProblem(401);
        group.MapPut("/profile", async (ProfileRequest request, HttpContext context, PublicSessionService sessions, PublicProfileService profile) =>
        {
            var user = await sessions.CallerAsync(context); if (user is null) { return Results.Unauthorized(); }
            return !await CsrfAsync(context) ? Results.StatusCode(400) : await profile.UpdateAsync(user, request, context);
        }).Produces(204).ProducesProblem(400).ProducesProblem(401).ProducesProblem(404).ProducesProblem(412).ProducesProblem(428).ProducesProblem(429);
        group.MapGet("/profile/photo", async (HttpContext context, PublicSessionService sessions, PublicProfileService profile) =>
        {
            var user = await sessions.CallerAsync(context); return user is null ? Results.Unauthorized() : await profile.ReadPhotoAsync(user, context);
        }).Produces<byte[]>(200, "image/webp").ProducesProblem(401).ProducesProblem(404).ProducesProblem(503);
        group.MapPut("/profile/photo", async (PhotoRequest request, HttpContext context, PublicSessionService sessions, PublicProfileService profile, ImageProcessor images, IImageStore storage) =>
        {
            var user = await sessions.CallerAsync(context); if (user is null) { return Results.Unauthorized(); }
            if (!await CsrfAsync(context)) { return Results.StatusCode(400); }
            if (!storage.Available) { return Results.StatusCode(503); }
            var processed = await images.TryProcessAsync(request.Base64, ImageProfile.Avatar, context.RequestAborted);
            if (processed.IsBusy) { return Results.StatusCode(429); }
            return processed.Content is null ? Invalid("photo") : await profile.PhotoAsync(user, processed.Content, context);
        }).Produces(204).ProducesProblem(400).ProducesProblem(401).ProducesProblem(404).ProducesProblem(412).ProducesProblem(428).ProducesProblem(429).ProducesProblem(503);
        group.MapDelete("/profile/photo", async (HttpContext context, PublicSessionService sessions, PublicProfileService profile) =>
        {
            var user = await sessions.CallerAsync(context); if (user is null) { return Results.Unauthorized(); }
            return !await CsrfAsync(context) ? Results.StatusCode(400) : await profile.PhotoAsync(user, null, context);
        }).Produces(204).ProducesProblem(400).ProducesProblem(401).ProducesProblem(404).ProducesProblem(412).ProducesProblem(428).ProducesProblem(429).ProducesProblem(503);
    }
    private static bool Challenge(string? id, string? value) => id is { Length: > 0 and <= 128 } && value is { Length: > 0 and <= 4096 };
    private static async Task<bool> CsrfAsync(HttpContext context, bool force = false)
    {
        if (!force && context.Request.Headers.ContainsKey("Authorization")) { return true; }
        try { await context.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(context); return true; }
        catch (AntiforgeryValidationException) { return false; }
    }
    internal static IResult Invalid(string field) => HuzstudioApiResults.Validation(new ApiValidationFailure(field, ApiValidationRule.Invalid));
}

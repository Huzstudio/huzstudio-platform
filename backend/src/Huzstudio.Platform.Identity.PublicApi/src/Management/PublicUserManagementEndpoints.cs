using Huzstudio.Platform.Hosting;
using System.Security.Cryptography;
using System.Text.Json;
using Huzstudio.Platform.Identity.Hosting;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Huzstudio.Platform.Identity.PublicApi;

internal static class PublicUserManagementEndpoints
{
    internal static void MapPublicUserManagement(this WebApplication app, ManagementAssertion assertions)
    {
        app.MapPublicUserSupport(assertions);
        app.MapGet("/internal/admin/v1/user-references/{id:guid}", async (Guid id, HttpContext context, PublicIdentityDbContext database) =>
        {
            if (await ActorAsync(assertions, context, "public-users.reference", []) is null) { return Results.Unauthorized(); }
            return await database.Users.AnyAsync(row => row.Id == id.ToString() && row.EmailConfirmed && !row.Disabled, context.RequestAborted) ? Results.NoContent() : Results.Conflict();
        });
        app.MapGet("/internal/admin/v1/users/{id:guid}", async (Guid id, HttpContext context, PublicIdentityDbContext database) =>
        {
            string? actor = await ActorAsync(assertions, context, "public-users.profile.read", []);
            if (actor is null) { return Results.Unauthorized(); }
            var user = await database.Users.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id.ToString(), context.RequestAborted);
            if (user is null) { return Results.NotFound(); }
            var profile = await database.Profiles.AsNoTracking().SingleOrDefaultAsync(row => row.UserId == user.Id, context.RequestAborted);
            string version = Version(user, profile);
            database.ManagementAudit.Add(new() { ActorId = actor, UserId = user.Id, Action = "profile_read" }); await database.SaveChangesAsync(context.RequestAborted);
            context.Response.Headers.ETag = "\"" + version + "\"";
            return Results.Ok(new ManagedUserDetail(user.Id, user.Email, user.EmailConfirmed, user.Disabled,
                profile is null ? null : new ProfileRequest(profile.FirstName, profile.LastName, profile.BirthDate, profile.CountryId,
                    profile.AdministrativeAreaId, profile.AdministrativeDistrictId, profile.PhoneNumber),
                profile is not null && (profile.LegacyCountryCode is not null || profile.LegacyCity is not null || profile.LegacyDistrict is not null), version));
        });
        foreach (string action in new[] { "profile", "status", "sessions/revoke" })
        {
            string operation = action;
            app.MapMethods("/internal/admin/v1/users/{id:guid}/" + operation, [operation == "sessions/revoke" ? "POST" : "PUT"], async (Guid id, HttpContext context, PublicIdentityDbContext database, PublicSessionService sessions, PlatformLocationSelectionValidator locations) =>
            {
                var token = context.RequestAborted;
                using var memory = new MemoryStream(); await context.Request.Body.CopyToAsync(memory, token); byte[] body = memory.ToArray();
                string? actor = await ActorAsync(assertions, context, "public-users.manage", body);
                if (actor is null) { return Results.Unauthorized(); }
                ProfileRequest? request = null; ManagedUserStatusRequest? status = null;
                try
                {
                    if (operation == "profile") { request = JsonSerializer.Deserialize<ProfileRequest>(body, new JsonSerializerOptions(JsonSerializerDefaults.Web)); if (!ProfileInput.Valid(request)) { return PublicAccountEndpoints.Invalid("profile"); } }
                    if (operation == "status") { status = JsonSerializer.Deserialize<ManagedUserStatusRequest>(body, new JsonSerializerOptions(JsonSerializerDefaults.Web)); if (status?.Disabled is null) { return PublicAccountEndpoints.Invalid("disabled"); } }
                }
                catch (JsonException) { return PublicAccountEndpoints.Invalid("$"); }
                if (operation == "profile")
                {
                    bool? validLocation = await locations.ValidateAsync(request!, token);
                    if (validLocation is null) { return Results.StatusCode(503); }
                    if (!validLocation.Value) { return PublicAccountEndpoints.Invalid("countryId"); }
                }
                await using var transaction = await database.Database.BeginTransactionAsync(token);
                var user = await database.Users.FromSqlInterpolated($"SELECT * FROM \"AspNetUsers\" WHERE \"Id\" = {id.ToString()} FOR UPDATE").SingleOrDefaultAsync(token);
                if (user is null) { return Results.NotFound(); }
                var profile = await database.Profiles.SingleOrDefaultAsync(row => row.UserId == user.Id, token);
                if (!context.Request.Headers.ContainsKey("If-Match")) { return Results.StatusCode(428); }
                if (context.Request.Headers.IfMatch.ToString() != "\"" + Version(user, profile) + "\"") { return Results.StatusCode(412); }
                string receipt = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(context.Request.Headers.Authorization.ToString())));
                database.ManagementReceipts.Add(new() { Id = receipt });
                try { await database.SaveChangesAsync(token); }
                catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }) { return Results.Conflict(); }
                if (operation == "profile")
                {
                    if (profile is null) { return Results.Conflict(); }
                    ProfileInput.Apply(profile, request!);
                }
                else
                {
                    await sessions.RevokeAllAsync(user, token);
                    if (operation == "status")
                    {
                        user.Disabled = status!.Disabled!.Value;
                        await database.Challenges.Where(row => row.UserId == user.Id).ExecuteDeleteAsync(token);
                        await database.ConfirmationOutbox.Where(row => row.UserId == user.Id).ExecuteDeleteAsync(token);
                    }
                }
                database.ManagementAudit.Add(new() { ActorId = actor, UserId = user.Id, Action = operation == "status" ? user.Disabled ? "access_disabled" : "access_enabled" : operation == "profile" ? "profile_updated" : "sessions_revoked" });
                database.AuditEvents.Add(new() { UserId = user.Id, Event = "administration_" + operation.Replace('/', '_') });
                try { await database.SaveChangesAsync(token); }
                catch (DbUpdateConcurrencyException) { return Results.StatusCode(412); }
                await transaction.CommitAsync(token); context.Response.Headers.ETag = "\"" + Version(user, profile) + "\"";
                return Results.NoContent();
            });
        }
    }
    internal static async Task<string?> ActorAsync(ManagementAssertion assertions, HttpContext context, string scope, byte[] body)
    {
        string authorization = context.Request.Headers.Authorization.ToString();
        return authorization.StartsWith("Bearer ", StringComparison.Ordinal) ? await assertions.ValidateAsync(authorization[7..], scope, context.Request.Method,
            context.Request.Path + context.Request.QueryString, body.Length == 0 ? "" : Convert.ToHexString(SHA256.HashData(body))) : null;
    }
    internal static string Version(PublicUser user, PublicProfile? profile) => Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(user.ConcurrencyStamp + ":" + profile?.Version)));
}

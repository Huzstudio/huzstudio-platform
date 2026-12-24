using System.Security.Cryptography;
using System.Text;
using Huzstudio.Platform.Hosting;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Huzstudio.Platform.Identity.PublicApi;

internal static class PublicUserSupportEndpoints
{
    internal static void MapPublicUserSupport(this WebApplication app, ManagementAssertion assertions)
    {
        foreach (string area in new[] { "security", "media", "photo" })
        {
            string selected = area;
            app.MapGet("/internal/admin/v1/users/{id:guid}/" + selected, async (Guid id, HttpContext context, PublicIdentityDbContext database, PublicProfileService profiles) =>
            {
                string scope = selected == "security" ? "public-users.security.read" : "public-users.media.read";
                string? actor = await PublicUserManagementEndpoints.ActorAsync(assertions, context, scope, []);
                if (actor is null) { return Results.Unauthorized(); }
                var token = context.RequestAborted;
                var user = await database.Users.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id.ToString(), token);
                if (user is null) { return Results.NotFound(); }
                var profile = await database.Profiles.AsNoTracking().SingleOrDefaultAsync(row => row.UserId == user.Id, token);
                database.ManagementAudit.Add(new() { ActorId = actor, UserId = user.Id, Action = selected + "_read" });
                await database.SaveChangesAsync(token);
                context.Response.Headers.ETag = "\"" + PublicUserManagementEndpoints.Version(user, profile) + "\"";
                if (selected == "photo") { return await profiles.ReadPhotoAsync(user, context); }
                if (selected == "media") { return Results.Ok(new ManagedUserMedia(profile?.PhotoKey is not null)); }
                var now = DateTimeOffset.UtcNow;
                int count = await database.Sessions.CountAsync(row => row.UserId == user.Id && row.RevokedAt == null && row.ExpiresAt > now, token);
                return Results.Ok(new ManagedUserSecurity(user.EmailConfirmed, user.Disabled, user.TwoFactorEnabled,
                    user.LockoutEnabled && user.LockoutEnd > now ? user.LockoutEnd : null, count));
            });
        }
        app.MapDelete("/internal/admin/v1/users/{id:guid}/photo", async (Guid id, HttpContext context, PublicIdentityDbContext database) =>
        {
            string? actor = await PublicUserManagementEndpoints.ActorAsync(assertions, context, "public-users.media.manage", []);
            if (actor is null) { return Results.Unauthorized(); }
            var token = context.RequestAborted;
            await using var transaction = await database.Database.BeginTransactionAsync(token);
            var user = await database.Users.FromSqlInterpolated($"SELECT * FROM \"AspNetUsers\" WHERE \"Id\" = {id.ToString()} FOR UPDATE").SingleOrDefaultAsync(token);
            if (user is null) { return Results.NotFound(); }
            var profile = await database.Profiles.SingleOrDefaultAsync(row => row.UserId == user.Id, token);
            if (!context.Request.Headers.ContainsKey("If-Match")) { return Results.StatusCode(428); }
            if (context.Request.Headers.IfMatch.ToString() != "\"" + PublicUserManagementEndpoints.Version(user, profile) + "\"") { return Results.StatusCode(412); }
            database.ManagementReceipts.Add(new() { Id = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(context.Request.Headers.Authorization.ToString()))) });
            try { await database.SaveChangesAsync(token); }
            catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }) { return Results.Conflict(); }
            if (profile?.PhotoKey is not null)
            {
                var photo = await database.PhotoObjects.SingleOrDefaultAsync(row => row.Key == profile.PhotoKey, token);
                if (photo is not null) { photo.PendingDelete = true; }
                profile.PhotoKey = null;
                profile.Version = Guid.NewGuid();
            }
            database.ManagementAudit.Add(new() { ActorId = actor, UserId = user.Id, Action = "photo_removed" });
            database.AuditEvents.Add(new() { UserId = user.Id, Event = "administration_photo_removed" });
            try { await database.SaveChangesAsync(token); }
            catch (DbUpdateConcurrencyException) { return Results.StatusCode(412); }
            await transaction.CommitAsync(token);
            context.Response.Headers.ETag = "\"" + PublicUserManagementEndpoints.Version(user, profile) + "\"";
            return Results.NoContent();
        });
    }
}

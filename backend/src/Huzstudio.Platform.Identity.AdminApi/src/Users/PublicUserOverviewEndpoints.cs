using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.AdminApi;

/// <summary>Read-only 360° view composed from each owning service; sections the caller cannot read are reported as forbidden.</summary>
internal static class PublicUserOverviewEndpoints
{
    internal static void MapPublicUserOverview(this WebApplication app)
    {
        app.MapGet("/admin/v1/users/{id:guid}/overview", async (Guid id, HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, PublicDirectoryClient directory, AdminDineClient dine) =>
        {
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            var token = context.RequestAborted; var p = actor.Permissions; string user = id.ToString();
            var profile = AdminServiceReply.From(await directory.SendAsync(actor.User.Id, "public-users.profile.read", HttpMethod.Get, "/internal/admin/v1/users/" + user, null, null, null, token));
            if (profile.Status == 404) { return Results.NotFound(); }
            var result = new JsonObject { ["profile"] = Section(profile) };
            result["security"] = p.Contains(AdminPermissions.PublicUsersSecurityRead)
                ? Section(AdminServiceReply.From(await directory.SendAsync(actor.User.Id, "public-users.security.read", HttpMethod.Get, "/internal/admin/v1/users/" + user + "/security", null, null, null, token))) : Forbidden();
            string[] organizations = [];
            if (p.Contains(AdminPermissions.OrganizationsRead))
            {
                var memberships = AdminServiceReply.From(await directory.SendAsync(actor.User.Id, "platform-organizations.read", HttpMethod.Get, "/internal/admin/v1/platform/user-memberships/" + user, null, null, null, token));
                result["organizations"] = Section(memberships);
                if (memberships.Ok && memberships.Json!["items"] is JsonArray items) { organizations = items.Select(item => item!["organizationId"]!.GetValue<string>()).Take(25).ToArray(); }
            }
            else { result["organizations"] = Forbidden(); }
            result["dineBusinesses"] = !p.Contains(AdminPermissions.DineRead) ? Forbidden() : organizations.Length == 0 ? Empty()
                : Section(await dine.GetAsync(actor.User.Id, "/internal/admin/v1/dine/businesses/by-organizations?ids=" + string.Join(',', organizations), token));
            result["mail"] = p.Contains(AdminPermissions.MailRead)
                ? Section(AdminServiceReply.From(await directory.SendAsync(actor.User.Id, "public-mail.read", HttpMethod.Get, "/internal/admin/v1/mail/messages?pageSize=10&userId=" + user, null, null, null, token))) : Forbidden();
            if (p.Contains(AdminPermissions.AuditRead))
            {
                var audit = await database.Audit.AsNoTracking().Where(row => row.TargetId == user).OrderByDescending(row => row.OccurredAt).Take(20)
                    .Select(row => new { row.Id, row.ActorId, row.Event, row.Outcome, row.OccurredAt }).ToArrayAsync(token);
                result["audit"] = new JsonObject { ["state"] = "available", ["data"] = System.Text.Json.JsonSerializer.SerializeToNode(audit, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web)) };
            }
            else { result["audit"] = Forbidden(); }
            if (p.Contains(AdminPermissions.TicketsRead))
            {
                var tickets = await database.Tickets.AsNoTracking().Where(row => row.TargetType == "public_user" && row.TargetId == user).OrderByDescending(row => row.UpdatedAt).Take(20)
                    .Select(row => new { row.Id, row.Subject, row.Status, row.Priority, row.UpdatedAt }).ToArrayAsync(token);
                result["tickets"] = new JsonObject { ["state"] = "available", ["data"] = System.Text.Json.JsonSerializer.SerializeToNode(tickets, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web)) };
            }
            else { result["tickets"] = Forbidden(); }
            sessions.Audit(actor.User.Id, "public_user", user, "public_overview_read", profile.Ok ? "success" : "unavailable"); await database.SaveChangesAsync(token);
            context.Response.Headers.CacheControl = "no-store";
            return Results.Ok(result);
        }).RequireAuthorization(AdminPermissions.PublicUsersProfileRead);
        app.MapPost("/admin/v1/users/{id:guid}/deletion/cancel", async (Guid id, HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, PublicDirectoryClient directory) =>
        {
            await using var transaction = await database.Database.BeginTransactionAsync(context.RequestAborted); await AdminSecurityLock.AcquireAsync(database, context.RequestAborted);
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            if (!actor.Permissions.Contains(AdminPermissions.PublicUsersDelete)) { return Results.Forbid(); }
            var result = await directory.SendAsync(actor.User.Id, "public-users.delete", HttpMethod.Post, "/internal/admin/v1/users/" + id + "/deletion", "{\"action\":\"cancel\"}"u8.ToArray(), null, context, context.RequestAborted);
            sessions.Audit(actor.User.Id, "public_user", id.ToString(), "public_deletion_cancelled", result is IStatusCodeHttpResult { StatusCode: >= 400 } ? "rejected" : "success");
            await database.SaveChangesAsync(context.RequestAborted); await transaction.CommitAsync(context.RequestAborted); return result;
        }).RequireAuthorization(AdminPermissions.PublicUsersDelete).AddEndpointFilter<AdminCsrfFilter>();
    }
    private static JsonObject Section(AdminServiceReply reply) => reply.Ok ? new JsonObject { ["state"] = "available", ["data"] = reply.Json!.DeepClone() } : new JsonObject { ["state"] = "unavailable" };
    private static JsonObject Forbidden() => new() { ["state"] = "forbidden" };
    private static JsonObject Empty() => new() { ["state"] = "available", ["data"] = new JsonObject { ["items"] = new JsonArray() } };
}

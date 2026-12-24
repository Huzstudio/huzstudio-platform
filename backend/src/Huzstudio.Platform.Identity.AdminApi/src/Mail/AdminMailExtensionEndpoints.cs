using System.Text;
using System.Text.Json.Nodes;

namespace Huzstudio.Platform.Identity.AdminApi;

/// <summary>Templates, preferences/unsubscribe overview and segment sends; content stays owned and encrypted by PublicApi.</summary>
internal static class AdminMailExtensionEndpoints
{
    internal static void MapAdminMailExtensions(this WebApplication app)
    {
        foreach (var route in new[] { ("GET", "templates", AdminPermissions.MailRead, "public-mail.read"), ("POST", "templates", AdminPermissions.MailTemplatesManage, "public-mail.templates"),
            ("GET", "templates/{id:guid}", AdminPermissions.MailRead, "public-mail.read"), ("PUT", "templates/{id:guid}", AdminPermissions.MailTemplatesManage, "public-mail.templates"),
            ("DELETE", "templates/{id:guid}", AdminPermissions.MailTemplatesManage, "public-mail.templates"), ("GET", "preferences", AdminPermissions.MailRead, "public-mail.read") })
        {
            var (method, path, permission, scope) = route;
            var endpoint = app.MapMethods("/admin/v1/mail/" + path, [method], async (HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, PublicDirectoryClient client) =>
            {
                if (context.Request.QueryString.ToString().Length > 2048 || context.Request.ContentLength > 32768) { return Results.BadRequest(); }
                bool write = method != "GET";
                await using var transaction = await database.Database.BeginTransactionAsync(context.RequestAborted);
                if (write) { await AdminSecurityLock.AcquireAsync(database, context.RequestAborted); }
                var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
                if (!actor.Permissions.Contains(permission)) { return Results.Forbid(); }
                using var stream = new MemoryStream(); await context.Request.Body.CopyToAsync(stream, context.RequestAborted);
                if (stream.Length > 32768) { return Results.BadRequest(); }
                string tail = context.Request.Path.ToString()["/admin/v1/mail/".Length..];
                var result = await client.SendAsync(actor.User.Id, scope, new(method), "/internal/admin/v1/mail/" + tail + context.Request.QueryString, stream.ToArray(), context.Request.Headers.IfMatch.ToString(), context, context.RequestAborted);
                sessions.Audit(actor.User.Id, "mail", context.Request.RouteValues["id"]?.ToString(), write ? "mail_template_" + method.ToLowerInvariant() : "mail_" + path.Split('/')[0] + "_read", result is IStatusCodeHttpResult { StatusCode: >= 400 } ? "rejected" : "success");
                await database.SaveChangesAsync(context.RequestAborted); await transaction.CommitAsync(context.RequestAborted); return result;
            }).RequireAuthorization(permission);
            if (method != "GET") { endpoint.AddEndpointFilter<AdminCsrfFilter>(); }
        }
        app.MapGet("/admin/v1/mail/segments/{segment}", async (string segment, string? organizationIds, HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, AdminSegmentResolver resolver) =>
        {
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            if (!actor.Permissions.Contains(AdminPermissions.DineRead)) { return Results.Forbid(); }
            var resolved = await resolver.ResolveAsync(actor.User.Id, segment, organizationIds?.Split(','), context.RequestAborted);
            sessions.Audit(actor.User.Id, "mail", null, "mail_segment_preview", resolved.Status == 200 ? "success" : "unavailable"); await database.SaveChangesAsync(context.RequestAborted);
            return resolved.Status == 200 ? Results.Ok(new { segment, organizations = resolved.Organizations, recipients = resolved.UserIds.Length, resolved.Truncated }) : Results.StatusCode(resolved.Status);
        }).RequireAuthorization(AdminPermissions.MailSend);
        app.MapPost("/admin/v1/mail/segment-messages", async (AdminSegmentMailRequest request, HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, AdminSegmentResolver resolver, PublicDirectoryClient client) =>
        {
            if (request.RequestId == Guid.Empty || request.Segment is null || request.Category is not ("operational" or "marketing")) { return AdminResults.Invalid("$"); }
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            if (!actor.Permissions.Contains(AdminPermissions.MailSend) || !actor.Permissions.Contains(AdminPermissions.DineRead)) { return Results.Forbid(); }
            var resolved = await resolver.ResolveAsync(actor.User.Id, request.Segment, request.OrganizationIds, context.RequestAborted);
            if (resolved.Status != 200) { return Results.StatusCode(resolved.Status); }
            if (resolved.UserIds.Length == 0) { return Results.Conflict(); }
            var body = new JsonObject
            {
                ["requestId"] = request.RequestId,
                ["subject"] = request.Subject,
                ["body"] = request.Body,
                ["audience"] = "segment",
                ["userIds"] = new JsonArray(resolved.UserIds.Select(id => (JsonNode?)id).ToArray()),
                ["scheduledAt"] = request.ScheduledAt,
                ["templateId"] = request.TemplateId,
                ["category"] = request.Category
            };
            var result = await client.SendAsync(actor.User.Id, "public-mail.send", HttpMethod.Post, "/internal/admin/v1/mail/messages", Encoding.UTF8.GetBytes(body.ToJsonString()), null, context, context.RequestAborted);
            sessions.Audit(actor.User.Id, "mail", request.RequestId.ToString(), "mail_segment_queued", result is IStatusCodeHttpResult { StatusCode: >= 400 } ? "rejected" : "success");
            await database.SaveChangesAsync(context.RequestAborted); return result;
        }).RequireAuthorization(AdminPermissions.MailSend).AddEndpointFilter<AdminCsrfFilter>();
    }
}

namespace Huzstudio.Platform.Identity.AdminApi;

internal static class PublicUserSupportClientExtensions
{
    internal static void MapPublicUserSupportClient(this WebApplication app)
    {
        foreach (string area in new[] { "security", "media", "photo" })
        {
            string selected = area;
            string permission = selected == "security" ? AdminPermissions.PublicUsersSecurityRead : AdminPermissions.PublicUsersMediaRead;
            app.MapGet("/admin/v1/users/{id:guid}/" + selected, async (Guid id, HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, PublicDirectoryClient client) =>
            {
                var actor = await sessions.ActorAsync(context);
                if (actor is null) { return Results.Unauthorized(); }
                var result = await client.SendAsync(actor.User.Id, selected == "security" ? "public-users.security.read" : "public-users.media.read", HttpMethod.Get,
                    "/internal/admin/v1/users/" + id + "/" + selected, null, null, context, context.RequestAborted);
                sessions.Audit(actor.User.Id, "public_user", id.ToString(), "public_" + selected + "_read", result is IStatusCodeHttpResult { StatusCode: >= 400 } ? "rejected" : "success");
                await database.SaveChangesAsync(context.RequestAborted);
                return result;
            }).RequireAuthorization(permission);
        }
        app.MapDelete("/admin/v1/users/{id:guid}/photo", async (Guid id, HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, PublicDirectoryClient client) =>
        {
            await using var transaction = await database.Database.BeginTransactionAsync(context.RequestAborted);
            await AdminSecurityLock.AcquireAsync(database, context.RequestAborted);
            var actor = await sessions.ActorAsync(context);
            if (actor is null) { return Results.Unauthorized(); }
            if (!actor.Permissions.Contains(AdminPermissions.PublicUsersMediaManage)) { return Results.Forbid(); }
            var result = await client.SendAsync(actor.User.Id, "public-users.media.manage", HttpMethod.Delete, "/internal/admin/v1/users/" + id + "/photo",
                null, context.Request.Headers.IfMatch.ToString(), context, context.RequestAborted);
            sessions.Audit(actor.User.Id, "public_user", id.ToString(), "public_photo_removed", result is IStatusCodeHttpResult { StatusCode: >= 400 } ? "rejected" : "success");
            await database.SaveChangesAsync(context.RequestAborted);
            await transaction.CommitAsync(context.RequestAborted);
            return result;
        }).RequireAuthorization(AdminPermissions.PublicUsersMediaManage).AddEndpointFilter<AdminCsrfFilter>();
    }
}

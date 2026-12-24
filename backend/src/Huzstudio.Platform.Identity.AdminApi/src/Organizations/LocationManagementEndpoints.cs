using Microsoft.AspNetCore.Http.Features;
namespace Huzstudio.Platform.Identity.AdminApi;

internal static class LocationManagementEndpoints
{
    internal static void MapLocationManagement(this WebApplication app)
    {
        foreach (string route in new[] { "entries", "entries/{id:long}", "source", "entries/{id:long}/status" })
        {
            bool write = route.EndsWith("status", StringComparison.Ordinal);
            string permission = write ? AdminPermissions.LocationsManage : AdminPermissions.LocationsRead;
            var endpoint = app.MapMethods("/admin/v1/locations/" + route, [write ? "PUT" : "GET"], async (HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, PublicDirectoryClient client) =>
            {
                if (context.Request.QueryString.ToString().Length > 2048 || context.Request.ContentLength > 1024) { return Results.BadRequest(); }
                await using var transaction = await database.Database.BeginTransactionAsync(context.RequestAborted);
                if (write) { await AdminSecurityLock.AcquireAsync(database, context.RequestAborted); }
                var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
                if (!actor.Permissions.Contains(permission)) { return Results.Forbid(); }
                var limit = context.Features.Get<IHttpMaxRequestBodySizeFeature>();
                if (limit is { IsReadOnly: false }) { limit.MaxRequestBodySize = 1024; }
                using var stream = new MemoryStream(); await context.Request.Body.CopyToAsync(stream, context.RequestAborted);
                string path = context.Request.Path.ToString()["/admin/v1/locations/".Length..];
                var result = await client.SendAsync(actor.User.Id, write ? "platform-locations.manage" : "platform-locations.read", new(context.Request.Method),
                    "/internal/admin/v1/locations/" + path + context.Request.QueryString, stream.ToArray(), context.Request.Headers.IfMatch.ToString(), context, context.RequestAborted);
                sessions.Audit(actor.User.Id, "location", context.Request.RouteValues["id"]?.ToString(), write ? "location_status_changed" : "locations_read",
                    result is IStatusCodeHttpResult { StatusCode: >= 400 } ? "rejected" : "success");
                await database.SaveChangesAsync(context.RequestAborted); await transaction.CommitAsync(context.RequestAborted);
                return result;
            }).RequireAuthorization(permission);
            if (write) { endpoint.AddEndpointFilter<AdminCsrfFilter>(); }
        }
    }
}

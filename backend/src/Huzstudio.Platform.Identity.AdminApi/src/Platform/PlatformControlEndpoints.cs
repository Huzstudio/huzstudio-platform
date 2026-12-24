namespace Huzstudio.Platform.Identity.AdminApi;

/// <summary>Maintenance announcements and feature flags; PlatformApi owns the data and evaluates flags for products.</summary>
internal static class PlatformControlEndpoints
{
    private static readonly (string Method, string Route, string Permission, string Scope)[] Routes = [
        ("GET", "announcements", AdminPermissions.AnnouncementsRead, "platform-announcements.read"),
        ("POST", "announcements", AdminPermissions.AnnouncementsManage, "platform-announcements.manage"),
        ("PUT", "announcements/{id:guid}", AdminPermissions.AnnouncementsManage, "platform-announcements.manage"),
        ("DELETE", "announcements/{id:guid}", AdminPermissions.AnnouncementsManage, "platform-announcements.manage"),
        ("GET", "feature-flags", AdminPermissions.FlagsRead, "platform-flags.read"),
        ("POST", "feature-flags", AdminPermissions.FlagsManage, "platform-flags.manage"),
        ("GET", "feature-flags/{key}", AdminPermissions.FlagsRead, "platform-flags.read"),
        ("PUT", "feature-flags/{key}", AdminPermissions.FlagsManage, "platform-flags.manage"),
        ("DELETE", "feature-flags/{key}", AdminPermissions.FlagsManage, "platform-flags.manage")];
    internal static void MapPlatformControls(this WebApplication app)
    {
        foreach (var route in Routes)
        {
            var (method, template, permission, scope) = route;
            var endpoint = app.MapMethods("/admin/v1/" + template, [method], async (HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, PublicDirectoryClient client) =>
            {
                if (context.Request.QueryString.ToString().Length > 1024 || context.Request.ContentLength > 16384) { return Results.BadRequest(); }
                string? key = context.Request.RouteValues["key"]?.ToString();
                if (key is not null && !(key.Length is >= 2 and <= 64 && key[0] is >= 'a' and <= 'z' && key.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '-' or '.'))) { return Results.NotFound(); }
                bool write = method != "GET";
                await using var transaction = await database.Database.BeginTransactionAsync(context.RequestAborted);
                if (write) { await AdminSecurityLock.AcquireAsync(database, context.RequestAborted); }
                var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
                if (!actor.Permissions.Contains(permission)) { return Results.Forbid(); }
                using var stream = new MemoryStream(); await context.Request.Body.CopyToAsync(stream, context.RequestAborted);
                if (stream.Length > 16384) { return Results.BadRequest(); }
                string path = context.Request.Path.ToString()["/admin/v1/".Length..];
                var result = await client.SendAsync(actor.User.Id, scope, new(method), "/internal/admin/v1/platform/" + path + context.Request.QueryString, stream.ToArray(), context.Request.Headers.IfMatch.ToString(), context, context.RequestAborted);
                sessions.Audit(actor.User.Id, template.StartsWith("announcements", StringComparison.Ordinal) ? "announcement" : "feature_flag", context.Request.RouteValues["id"]?.ToString() ?? key,
                    write ? "platform_control_" + method.ToLowerInvariant() : "platform_control_read", result is IStatusCodeHttpResult { StatusCode: >= 400 } ? "rejected" : "success");
                await database.SaveChangesAsync(context.RequestAborted); await transaction.CommitAsync(context.RequestAborted); return result;
            }).RequireAuthorization(permission);
            if (method != "GET") { endpoint.AddEndpointFilter<AdminCsrfFilter>(); }
        }
    }
}

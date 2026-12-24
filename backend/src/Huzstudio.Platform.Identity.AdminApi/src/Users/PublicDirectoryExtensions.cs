using Huzstudio.Platform.Hosting;
using Microsoft.EntityFrameworkCore;
using Huzstudio.Platform.Identity.Hosting;

namespace Huzstudio.Platform.Identity.AdminApi;

internal static class PublicDirectoryExtensions
{
    internal static void AddPublicDirectoryClient(this WebApplicationBuilder builder)
    {
        string? address = builder.Configuration["Management:PublicBaseUrl"], key = builder.Configuration["Management:SigningKey"];
        if (!string.IsNullOrEmpty(key)) { _ = new ManagementAssertion(key); }
        if (!string.IsNullOrEmpty(address) && (!Uri.TryCreate(address, UriKind.Absolute, out var uri) || uri.UserInfo.Length != 0 || uri.AbsolutePath != "/" || uri.Query.Length != 0 || uri.Fragment.Length != 0
            || uri.Scheme != "https" && !(builder.Environment.IsDevelopment() && uri.Scheme == "http" && uri.IsLoopback)))
        { throw new InvalidOperationException("Management public backend requires an explicit HTTPS origin (loopback HTTP in Development only)."); }
        string? platformKey = builder.Configuration["Management:PlatformSigningKey"];
        if (!string.IsNullOrEmpty(platformKey)) { _ = new ManagementAssertion(platformKey, "huzstudio-platform-management"); }
        string? platform = builder.Configuration["Management:PlatformBaseUrl"];
        if (!string.IsNullOrEmpty(platform) && (!Uri.TryCreate(platform, UriKind.Absolute, out var platformUri) || platformUri.UserInfo.Length != 0 || platformUri.AbsolutePath != "/" || platformUri.Query.Length != 0 || platformUri.Fragment.Length != 0
            || platformUri.Scheme != "https" && !(builder.Environment.IsDevelopment() && platformUri.Scheme == "http" && platformUri.IsLoopback)))
        { throw new InvalidOperationException("Platform management requires an explicit HTTPS origin."); }
        builder.Services.AddScoped<PublicDirectoryClient>();
        builder.Services.AddHttpClient("Huzstudio.Management", client => client.Timeout = TimeSpan.FromSeconds(3))
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false, ConnectTimeout = TimeSpan.FromSeconds(1), MaxConnectionsPerServer = 2 });
        builder.Logging.AddFilter("System.Net.Http.HttpClient.Huzstudio.Management", LogLevel.None);
    }
    internal static void MapPublicDirectoryClient(this WebApplication app)
    {
        app.MapPublicUserSupportClient();
        app.MapGet("/admin/v1/users/{id:guid}", async (Guid id, HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, PublicDirectoryClient client) =>
        {
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            var result = await client.SendAsync(actor.User.Id, "public-users.profile.read", HttpMethod.Get, "/internal/admin/v1/users/" + id, null, null, context, context.RequestAborted);
            sessions.Audit(actor.User.Id, "public_user", id.ToString(), "public_profile_read", result is IStatusCodeHttpResult { StatusCode: >= 400 } ? "rejected" : "success"); await database.SaveChangesAsync(context.RequestAborted); return result;
        }).RequireAuthorization(AdminPermissions.PublicUsersProfileRead);
        foreach (string action in new[] { "profile", "status", "sessions/revoke" })
        {
            string operation = action;
            app.MapMethods("/admin/v1/users/{id:guid}/" + operation, [operation == "sessions/revoke" ? "POST" : "PUT"], async (Guid id, HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, PublicDirectoryClient client) =>
            {
                await using var transaction = await database.Database.BeginTransactionAsync(context.RequestAborted); await AdminSecurityLock.AcquireAsync(database, context.RequestAborted);
                var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
                if (!actor.Permissions.Contains(AdminPermissions.PublicUsersManage)) { return Results.Forbid(); }
                using var body = new MemoryStream(); await context.Request.Body.CopyToAsync(body, context.RequestAborted);
                var result = await client.SendAsync(actor.User.Id, "public-users.manage", new HttpMethod(context.Request.Method), "/internal/admin/v1/users/" + id + "/" + operation,
                    body.ToArray(), context.Request.Headers.IfMatch.ToString(), context, context.RequestAborted);
                sessions.Audit(actor.User.Id, "public_user", id.ToString(), "public_" + operation.Replace('/', '_'), result is IStatusCodeHttpResult { StatusCode: >= 400 } ? "rejected" : "success");
                await database.SaveChangesAsync(context.RequestAborted); await transaction.CommitAsync(context.RequestAborted); return result;
            }).RequireAuthorization(AdminPermissions.PublicUsersManage).AddEndpointFilter<AdminCsrfFilter>();
        }

        app.MapGet("/admin/v1/users", async (int? pageSize, string? search, string? cursor, string? state, int? countryId, HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, PublicDirectoryClient client) =>
        {
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            if (pageSize is < 1 or > 100 || search?.Length > 100 || cursor?.Length > 4096 || state is not (null or "" or "active" or "frozen" or "deletion" or "disabled" or "unconfirmed" or "mfa" or "no_mfa") || countryId is < 1) { return AdminResults.Invalid("query"); }
            // Security-derived filters reveal account security posture; they require the separate security permission.
            if (state is "mfa" or "no_mfa" or "frozen" or "deletion" && !actor.Permissions.Contains(AdminPermissions.PublicUsersSecurityRead)) { return Results.Forbid(); }
            var result = await client.ReadAsync(actor.User.Id, pageSize, search, cursor, context.RequestAborted, state, countryId);
            sessions.Audit(actor.User.Id, "public_users", null, "public_directory_read", result is IStatusCodeHttpResult { StatusCode: >= 400 } ? "unavailable" : "success");
            await database.SaveChangesAsync(context.RequestAborted); return result;
        }).RequireAuthorization(AdminPermissions.PublicUsersRead).Produces(200).ProducesProblem(400).ProducesProblem(401).ProducesProblem(403).ProducesProblem(503);
    }
}

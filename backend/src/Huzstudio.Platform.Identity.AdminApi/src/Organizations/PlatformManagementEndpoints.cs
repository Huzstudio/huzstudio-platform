using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.AdminApi;

internal static class PlatformManagementEndpoints
{
    internal static void MapPlatformManagement(this WebApplication app)
    {
        foreach (string route in new[] { "organizations", "organizations/{id:guid}", "organizations/{id:guid}/members/{userId:guid}", "organizations/{id:guid}/products/{productId}", "products", "products/{productId}" })
        {
            string template = route;
            foreach (string method in Methods(template))
            {
                bool write = method != "GET"; bool products = route.StartsWith("products", StringComparison.Ordinal);
                string permission = products ? write ? AdminPermissions.ProductsManage : AdminPermissions.ProductsRead : write ? AdminPermissions.OrganizationsManage : AdminPermissions.OrganizationsRead;
                var endpoint = app.MapMethods("/admin/v1/" + route, [method], async (HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, PublicDirectoryClient client) =>
                {
                    if (context.Request.QueryString.ToString().Length > 8192) { return Results.BadRequest(); }
                    await using var transaction = await database.Database.BeginTransactionAsync(context.RequestAborted);
                    if (write) { await AdminSecurityLock.AcquireAsync(database, context.RequestAborted); }
                    var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
                    if (!actor.Permissions.Contains(permission)) { return Results.Forbid(); }
                    using var stream = new MemoryStream(); await context.Request.Body.CopyToAsync(stream, context.RequestAborted); byte[] body = stream.ToArray();
                    if (write && (template == "organizations" || template.Contains("/members/", StringComparison.Ordinal) && context.Request.Method == "PUT"))
                    {
                        string? userId = context.Request.RouteValues["userId"]?.ToString();
                        if (template == "organizations")
                        {
                            try { using var json = JsonDocument.Parse(body); userId = json.RootElement.TryGetProperty("ownerUserId", out var owner) ? owner.GetString() : null; }
                            catch (Exception error) when (error is JsonException or InvalidOperationException) { return Results.BadRequest(); }
                        }
                        if (!Guid.TryParse(userId, out _)) { return Results.BadRequest(); }
                        var referenced = await client.SendAsync(actor.User.Id, "public-users.reference", HttpMethod.Get, "/internal/admin/v1/user-references/" + userId, null, null, null, context.RequestAborted);
                        if (referenced is not IStatusCodeHttpResult { StatusCode: 204 }) { return referenced; }
                    }
                    string path = context.Request.Path.ToString()["/admin/v1/".Length..];
                    var result = await client.SendAsync(actor.User.Id, write ? "platform-organizations.manage" : "platform-organizations.read", new(context.Request.Method), "/internal/admin/v1/platform/" + path + context.Request.QueryString,
                        body, context.Request.Headers.IfMatch.ToString(), context, context.RequestAborted);
                    sessions.Audit(actor.User.Id, products ? "product" : "organization", context.Request.RouteValues["id"]?.ToString() ?? context.Request.RouteValues["productId"]?.ToString(), write ? "platform_management_write" : "platform_management_read",
                        result is IStatusCodeHttpResult { StatusCode: >= 400 } ? "rejected" : "success");
                    await database.SaveChangesAsync(context.RequestAborted); await transaction.CommitAsync(context.RequestAborted); return result;
                }).RequireAuthorization(permission);
                if (write) { endpoint.AddEndpointFilter<AdminCsrfFilter>(); }
            }
        }
    }
    private static string[] Methods(string route) => route switch
    {
        "organizations" => ["GET", "POST"],
        "organizations/{id:guid}" => ["GET", "PUT"],
        "products" => ["GET", "POST"],
        "products/{productId}" => ["GET", "PUT"],
        _ => ["PUT", "DELETE"]
    };
}

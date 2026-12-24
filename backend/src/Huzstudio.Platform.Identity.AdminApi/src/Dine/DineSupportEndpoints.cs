using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http.Features;
namespace Huzstudio.Platform.Identity.AdminApi;

internal static class DineSupportEndpoints
{
    private static readonly (string Method, string Path, string Permission)[] Routes = [
        ("GET", "/workspace", AdminPermissions.DineSupportRead),
        ("POST", "/workspace", AdminPermissions.DineContentManage),
        ("PUT", "/workspace", AdminPermissions.DineContentManage),
        ("GET", "/summary", AdminPermissions.DineSupportRead),
        ("GET", "/menus", AdminPermissions.DineSupportRead),
        ("POST", "/menus", AdminPermissions.DineContentManage),
        ("GET", "/menus/{menuId:guid}", AdminPermissions.DineSupportRead),
        ("PUT", "/menus/{menuId:guid}", AdminPermissions.DineContentManage),
        ("DELETE", "/menus/{menuId:guid}", AdminPermissions.DineContentManage),
        ("GET", "/menus/{menuId:guid}/categories", AdminPermissions.DineSupportRead),
        ("POST", "/menus/{menuId:guid}/categories", AdminPermissions.DineContentManage),
        ("GET", "/menus/{menuId:guid}/categories/{categoryId:guid}", AdminPermissions.DineSupportRead),
        ("PUT", "/menus/{menuId:guid}/categories/{categoryId:guid}", AdminPermissions.DineContentManage),
        ("DELETE", "/menus/{menuId:guid}/categories/{categoryId:guid}", AdminPermissions.DineContentManage),
        ("GET", "/menus/{menuId:guid}/products", AdminPermissions.DineSupportRead),
        ("POST", "/menus/{menuId:guid}/products", AdminPermissions.DineContentManage),
        ("GET", "/menus/{menuId:guid}/products/{productId:guid}", AdminPermissions.DineSupportRead),
        ("PUT", "/menus/{menuId:guid}/products/{productId:guid}", AdminPermissions.DineContentManage),
        ("DELETE", "/menus/{menuId:guid}/products/{productId:guid}", AdminPermissions.DineContentManage),
        ("GET", "/products/{productId:guid}/options", AdminPermissions.DineSupportRead),
        ("GET", "/menus/{menuId:guid}/draft", AdminPermissions.DineSupportRead),
        ("GET", "/menus/{menuId:guid}/experience", AdminPermissions.DineSupportRead),
        ("PUT", "/menus/{menuId:guid}/experience", AdminPermissions.DineContentManage),
        ("POST", "/menus/{menuId:guid}/publication", AdminPermissions.DinePublish),
        ("GET", "/publications", AdminPermissions.DineSupportRead),
        ("POST", "/menus/{menuId:guid}/duplicate", AdminPermissions.DineContentManage),
        ("POST", "/menus/{menuId:guid}/products/{productId:guid}/duplicate", AdminPermissions.DineContentManage),
        ("POST", "/menus/{menuId:guid}/reorder", AdminPermissions.DineContentManage),
        ("POST", "/menus/{menuId:guid}/bulk-products", AdminPermissions.DineContentManage),
        ("POST", "/menus/{menuId:guid}/shift", AdminPermissions.DineContentManage),
        ("GET", "/menus/{menuId:guid}/archive", AdminPermissions.DineSupportRead),
        ("POST", "/archive", AdminPermissions.DineBackupsManage),
        ("POST", "/archives/import", AdminPermissions.DineBackupsManage),
        ("POST", "/backups", AdminPermissions.DineContentManage),
        ("GET", "/backups/{backupId:guid}", AdminPermissions.DineSupportRead),
        ("POST", "/archives/validate-images", AdminPermissions.DineContentManage),
        ("POST", "/menus/{menuId:guid}/backups", AdminPermissions.DineContentManage),
        ("GET", "/backups", AdminPermissions.DineSupportRead),
        ("POST", "/backups/{backupId:guid}/restore", AdminPermissions.DineBackupsManage),
        ("GET", "/operation-events", AdminPermissions.DineSupportRead),
        ("GET", "/usage", AdminPermissions.DineSupportRead),
        ("GET", "/domains", AdminPermissions.DineSupportRead),
        ("GET", "/domains/availability", AdminPermissions.DineSupportRead),
        ("POST", "/domains", AdminPermissions.DineDomainsManage),
        ("PUT", "/domains", AdminPermissions.DineDomainsManage),
        ("GET", "/domains/setup", AdminPermissions.DineSupportRead),
        ("POST", "/domains/verify", AdminPermissions.DineDomainsManage),
        ("POST", "/domains/activate", AdminPermissions.DineDomainsManage),
        ("POST", "/assets", AdminPermissions.DineMediaManage),
        ("GET", "/assets/info", AdminPermissions.DineSupportRead),
        ("GET", "/assets/preview", AdminPermissions.DineSupportRead),
        ("GET", "/assets/content", AdminPermissions.DineSupportRead),
        ("GET", "/assets/unused", AdminPermissions.DineSupportRead),
        ("POST", "/assets/unused/cleanup", AdminPermissions.DineMediaManage),
        ("GET", "/membership", AdminPermissions.DineSupportRead),
        ("GET", "/menus/{menuId:guid}/editor", AdminPermissions.DineSupportRead),
        ("GET", "/analytics", AdminPermissions.DineSupportRead),
        ("GET", "/support-history", AdminPermissions.DineSupportRead),
        ("GET", "/support-notes", AdminPermissions.DineSupportRead),
        ("POST", "/support-notes", AdminPermissions.DineContentManage),
        ("PUT", "/support-notes/{noteId:guid}", AdminPermissions.DineContentManage),
        ("GET", "/assets", AdminPermissions.DineSupportRead),
        ("GET", "/menus/{menuId:guid}/versions", AdminPermissions.DineSupportRead),
        ("GET", "/menus/{menuId:guid}/versions/{versionId:guid}", AdminPermissions.DineSupportRead),
        ("POST", "/menus/{menuId:guid}/versions/{versionId:guid}/restore", AdminPermissions.DineBackupsManage),    ];
    internal static void MapDineSupport(this WebApplication app)
    {
        app.Use(async (http, next) =>
        {
            bool support = http.Request.Path.StartsWithSegments("/admin/v1/dine/support");
            int limit = support ? http.Request.Path.Value!.EndsWith("/assets", StringComparison.Ordinal) ? 8 * 1024 * 1024 : 2 * 1024 * 1024 : 16384;
            if (http.Request.ContentLength > limit) { http.Response.StatusCode = 413; return; }
            var original = http.Request.Body;
            http.Request.Body = new AdminRequestBodyStream(original, limit);
            try { await next(http); } finally { http.Request.Body = original; }
        });
        foreach (var route in Routes)
        {
            var endpoint = app.MapMethods("/admin/v1/dine/support/{organizationId:guid}" + route.Path, [route.Method], async (HttpContext http, AdminSessionService sessions, AdminIdentityDbContext db, IHttpClientFactory clients, IConfiguration config, PublicDirectoryClient directory) =>
            {
                var actor = await sessions.ActorAsync(http);
                if (actor is null)
                {
                    return Results.Unauthorized();
                }

                if (!actor.Permissions.Contains(AdminPermissions.DineSupportRead) || !actor.Permissions.Contains(route.Permission) || (route.Method == "DELETE" && route.Path == "/menus/{menuId:guid}" && !actor.Permissions.Contains(AdminPermissions.DinePublish)))
                {
                    return Results.Forbid();
                }

                if (route.Method == "POST" && route.Path == "/workspace")
                {
                    if (!actor.Permissions.Contains(AdminPermissions.OrganizationsRead)) { return Results.Forbid(); }
                    var organization = await directory.SendAsync(actor.User.Id, "platform-organizations.read", HttpMethod.Get, "/internal/admin/v1/platform/organizations/" + http.Request.RouteValues["organizationId"], null, null, null, http.RequestAborted);
                    if (organization is not IStatusCodeHttpResult { StatusCode: 200 }) { return organization; }
                }
                bool write = route.Method != "GET";
                byte[] body = []; string command = "", reason = "";
                if (write)
                {
                    var feature = http.Features.Get<IHttpMaxRequestBodySizeFeature>();
                    int limit = route.Path == "/assets" ? 8 * 1024 * 1024 : 2 * 1024 * 1024;
                    if (feature is { IsReadOnly: false })
                    {
                        feature.MaxRequestBodySize = limit;
                    }

                    using var buffer = new MemoryStream(); byte[] chunk = new byte[8192]; int count;
                    while ((count = await http.Request.Body.ReadAsync(chunk, http.RequestAborted)) > 0) { if (buffer.Length + count > limit) { return Results.StatusCode(413); } await buffer.WriteAsync(chunk.AsMemory(0, count), http.RequestAborted); }
                    try
                    {
                        var input = JsonNode.Parse(buffer.ToArray())!.AsObject();
                        if (input.Any(x => x.Key is not ("commandId" or "reason" or "data")))
                        {
                            return Results.BadRequest();
                        }

                        command = input["commandId"]!.GetValue<string>(); reason = input["reason"]!.GetValue<string>().Trim();
                        if (!Guid.TryParseExact(command, "D", out var identifier) || identifier == Guid.Empty || reason.Length < 5 || reason.Length > 500 || reason.Any(char.IsControl))
                        {
                            return Results.BadRequest();
                        }

                        body = Encoding.UTF8.GetBytes(input["data"]!.AsObject().ToJsonString());
                        reason = Convert.ToBase64String(Encoding.UTF8.GetBytes(reason));
                    }
                    catch (Exception e) when (e is System.Text.Json.JsonException or InvalidOperationException or NullReferenceException) { return Results.BadRequest(); }
                    await using var tx = await db.Database.BeginTransactionAsync(http.RequestAborted);
                    await AdminSecurityLock.AcquireAsync(db, http.RequestAborted);
                    actor = await sessions.ActorAsync(http);
                    if (actor is null)
                    {
                        return Results.Unauthorized();
                    }

                    if (!actor.Permissions.Contains(AdminPermissions.DineSupportRead) || !actor.Permissions.Contains(route.Permission) || (route.Method == "DELETE" && route.Path == "/menus/{menuId:guid}" && !actor.Permissions.Contains(AdminPermissions.DinePublish)))
                    {
                        return Results.Forbid();
                    }

                    sessions.Audit(actor.User.Id, "dine_support", http.Request.RouteValues["organizationId"]!.ToString(), "dine_support_requested", "pending");
                    await db.SaveChangesAsync(http.RequestAborted); await tx.CommitAsync(http.RequestAborted);
                }
                var result = await Send(http, actor.User.Id, clients, config, body, command, reason);
                sessions.Audit(actor.User.Id, "dine_support", http.Request.RouteValues["organizationId"]!.ToString(), write ? "dine_support_result" : "dine_support_read", result is IStatusCodeHttpResult { StatusCode: >= 400 } ? "unavailable" : "success");
                using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(3)); await db.SaveChangesAsync(cleanup.Token);
                http.Response.Headers.CacheControl = "no-store"; return result;
            }).RequireAuthorization();
            if (route.Method != "GET")
            {
                endpoint.AddEndpointFilter<AdminCsrfFilter>();
            }
        }
    }
    private static async Task<IResult> Send(HttpContext http, string actor, IHttpClientFactory clients, IConfiguration config, byte[] body, string command, string reason)
    {
        if (http.Request.QueryString.ToString().Length > 8192)
        {
            return Results.BadRequest();
        }

        string? origin = config["Management:DineBaseUrl"], key = config["Management:DineSigningKey"];
        if (string.IsNullOrEmpty(origin) || string.IsNullOrEmpty(key))
        {
            return Results.StatusCode(503);
        }

        string path = "/internal" + http.Request.Path + http.Request.QueryString;
        using var request = new HttpRequestMessage(new(http.Request.Method), new Uri(new Uri(origin), path));
        string timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        string message = $"dine-support.v1\n{actor}\n{timestamp}\n{http.Request.Method}\n{request.RequestUri!.PathAndQuery}\n{command}\n{reason}\n{Convert.ToHexString(SHA256.HashData(body))}";
        request.Headers.Add("X-Dine-Actor", actor); request.Headers.Add("X-Dine-Time", timestamp);
        request.Headers.Add("X-Dine-Command", command); request.Headers.Add("X-Dine-Reason", reason);
        request.Headers.Add("X-Dine-Signature", Convert.ToHexString(HMACSHA256.HashData(Convert.FromBase64String(key), Encoding.UTF8.GetBytes(message))));
        if (http.Request.Method != "GET") { request.Content = new ByteArrayContent(body); request.Content.Headers.ContentType = new("application/json"); }
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(http.RequestAborted); deadline.CancelAfter(TimeSpan.FromSeconds(8));
        try
        {
            using var client = clients.CreateClient("Huzstudio.DineSupport");
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token);
            int status = (int)response.StatusCode;
            if (status is 400 or 403 or 404 or 409 or 412 or 413 or 415 or 428 or 429)
            {
                return Results.StatusCode(status);
            }

            if (status == 204)
            {
                return Results.NoContent();
            }

            bool image = http.Request.Path.Value!.EndsWith("/assets/preview", StringComparison.Ordinal) || http.Request.Path.Value.EndsWith("/assets/content", StringComparison.Ordinal);
            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentType?.MediaType != (image ? "image/webp" : "application/json"))
            {
                return Results.StatusCode(503);
            }

            using var output = new MemoryStream(); await using var stream = await response.Content.ReadAsStreamAsync(deadline.Token); byte[] chunk = new byte[8192]; int count;
            while ((count = await stream.ReadAsync(chunk, deadline.Token)) > 0) { if (output.Length + count > 8 * 1024 * 1024) { return Results.StatusCode(503); } await output.WriteAsync(chunk.AsMemory(0, count), deadline.Token); }
            return image ? Results.Bytes(output.ToArray(), "image/webp") : Results.Content(Encoding.UTF8.GetString(output.ToArray()), "application/json", Encoding.UTF8, status);
        }
        catch (Exception e) when (e is HttpRequestException or IOException or OperationCanceledException) { return Results.StatusCode(503); }
    }
}

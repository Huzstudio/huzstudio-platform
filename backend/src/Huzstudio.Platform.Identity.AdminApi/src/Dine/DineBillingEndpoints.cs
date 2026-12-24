using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http.HttpResults;
namespace Huzstudio.Platform.Identity.AdminApi;

internal static class DineBillingEndpoints
{
    internal static void MapDineBillingAdministration(this WebApplication app)
    {
        foreach (string route in new[] { "subscriptions", "orders", "webhooks", "settings", "catalog", "catalog/products", "catalog/commands", "reports", "discounts", "reconciliation", "businesses/{id:guid}", "businesses/{id:guid}/provider", "businesses/{id:guid}/customer", "businesses/{id:guid}/orders/{orderId:guid}/invoice", "businesses/{id:guid}/preview" })
        {
            app.MapGet("/admin/v1/dine/billing/" + route, async (HttpContext context, AdminSessionService sessions, AdminIdentityDbContext db, IHttpClientFactory clients, IConfiguration config, PublicDirectoryClient directory) =>
            {
                var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
                if (!actor.Permissions.Contains(AdminPermissions.DineBillingRead)) { return Results.Forbid(); }
                if (context.Request.Path.Value!.EndsWith("/preview", StringComparison.Ordinal))
                {
                    string action = context.Request.Query["action"].ToString();
                    if (!actor.Permissions.Contains(action == "refund" ? AdminPermissions.DineBillingRefund : AdminPermissions.DineBillingManage)) { return Results.Forbid(); }
                }
                var result = await Send(context, actor.User.Id, clients, config, null);
                if (route is "subscriptions" or "businesses/{id:guid}" && result is ContentHttpResult { StatusCode: 200, ResponseContent: not null } content)
                {
                    var payload = JsonNode.Parse(content.ResponseContent)!.AsObject();
                    var rows = route == "subscriptions" ? payload["items"]!.AsArray().Select(x => x!.AsObject()).ToArray() : [payload["subscription"]!.AsObject()];
                    await Owners(rows, actor.User.Id, directory, context.RequestAborted);
                    result = Results.Json(payload);
                }
                context.Response.Headers.CacheControl = "no-store";
                sessions.Audit(actor.User.Id, "dine_billing", context.Request.RouteValues["id"]?.ToString(), "dine_billing_read", result is IStatusCodeHttpResult { StatusCode: >= 400 } ? "unavailable" : "success");
                await db.SaveChangesAsync(context.RequestAborted); return result;
            }).RequireAuthorization(AdminPermissions.DineBillingRead);
        }
        foreach (string suffix in new[] { "businesses/{id:guid}/commands", "businesses/{id:guid}/commands/{commandId:guid}/reconcile", "catalog/preview", "catalog/commands", "catalog/commands/{commandId:guid}/reconcile" })
        {
            app.MapPost("/admin/v1/dine/billing/" + suffix, async (HttpContext context, AdminSessionService sessions, AdminIdentityDbContext db, IHttpClientFactory clients, IConfiguration config) =>
            {
                var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
                using var buffer = new MemoryStream(); byte[] chunk = new byte[4096]; int count;
                while ((count = await context.Request.Body.ReadAsync(chunk, context.RequestAborted)) > 0)
                { if (buffer.Length + count > 16384) { return Results.BadRequest(); } await buffer.WriteAsync(chunk.AsMemory(0, count), context.RequestAborted); }
                byte[] body = buffer.ToArray(); JsonObject input;
                try { input = JsonNode.Parse(body)?.AsObject() ?? throw new System.Text.Json.JsonException(); } catch (Exception error) when (error is System.Text.Json.JsonException or InvalidOperationException) { return Results.BadRequest(); }
                string? action;
                if (context.Request.Path.Value!.EndsWith("/reconcile", StringComparison.Ordinal)) { action = "reconcile"; }
                else if (input["action"] is not JsonValue actionNode || !actionNode.TryGetValue<string>(out action)) { return Results.BadRequest(); }
                await using (var authorization = await db.Database.BeginTransactionAsync(context.RequestAborted))
                {
                    await AdminSecurityLock.AcquireAsync(db, context.RequestAborted);
                    actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
                    if (!actor.Permissions.Contains(AdminPermissions.DineBillingRead) || !actor.Permissions.Contains(suffix.StartsWith("catalog/", StringComparison.Ordinal) ? AdminPermissions.DineBillingCatalogManage : action == "refund" ? AdminPermissions.DineBillingRefund : AdminPermissions.DineBillingManage)) { return Results.Forbid(); }
                    // Persist audit intent before a request capable of creating a financial side effect.
                    sessions.Audit(actor.User.Id, "dine_billing", context.Request.RouteValues["id"]?.ToString(), "dine_billing_command_requested", "pending");
                    await db.SaveChangesAsync(context.RequestAborted);
                    await authorization.CommitAsync(context.RequestAborted);
                }
                var result = await Send(context, actor.User.Id, clients, config, body);
                sessions.Audit(actor.User.Id, "dine_billing", context.Request.RouteValues["id"]?.ToString(), "dine_billing_command_result", result is IStatusCodeHttpResult { StatusCode: >= 400 } ? "unknown_or_rejected" : "recorded");
                using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(3)); await db.SaveChangesAsync(cleanup.Token);
                context.Response.Headers.CacheControl = "no-store"; return result;
            }).RequireAuthorization().AddEndpointFilter<AdminCsrfFilter>();
        }
    }
    private static async Task Owners(JsonObject[] rows, string actor, PublicDirectoryClient directory, CancellationToken ct)
    {
        foreach (var row in rows) { row["owners"] = new JsonArray(); row["ownersState"] = "unavailable"; row["ownersTruncated"] = false; }
        if (rows.Length == 0) { return; }
        string ids = string.Join(',', rows.Select(x => x["organizationId"]!.GetValue<string>()).Distinct());
        var response = await directory.SendAsync(actor, "platform-billing-owners.read", HttpMethod.Get, "/internal/admin/v1/platform/billing-owners?ids=" + ids, null, null, null, ct);
        if (response is not ContentHttpResult { StatusCode: 200, ResponseContent: not null } content) { return; }
        var organizations = JsonNode.Parse(content.ResponseContent)!["items"]!.AsArray();
        var users = organizations.SelectMany(x => x!["userIds"]!.AsArray()).Select(x => x!.GetValue<string>()).Distinct().ToArray();
        JsonArray profiles = new();
        if (users.Length > 0)
        {
            var userResponse = await directory.SendAsync(actor, "public-billing-owners.read", HttpMethod.Get, "/internal/admin/v1/billing-owner-summaries?ids=" + string.Join(',', users), null, null, null, ct);
            if (userResponse is not ContentHttpResult { StatusCode: 200, ResponseContent: not null } userContent) { return; }
            profiles = JsonNode.Parse(userContent.ResponseContent)!["items"]!.AsArray();
        }
        foreach (var row in rows)
        {
            var owners = organizations.FirstOrDefault(x => x!["organizationId"]!.GetValue<string>() == row["organizationId"]!.GetValue<string>());
            row["ownersState"] = "available"; row["ownersTruncated"] = owners?["truncated"]?.DeepClone() ?? JsonValue.Create(false);
            if (owners is null) { continue; }
            row["owners"] = new JsonArray(owners["userIds"]!.AsArray().Select(id => profiles.FirstOrDefault(x => x!["id"]!.GetValue<string>() == id!.GetValue<string>())?.DeepClone()
                ?? new JsonObject { ["id"] = id!.GetValue<string>(), ["email"] = null, ["firstName"] = "", ["lastName"] = "" }).ToArray());
        }
    }
    private static async Task<IResult> Send(HttpContext context, string actor, IHttpClientFactory clients, IConfiguration config, byte[]? body)
    {
        if (context.Request.QueryString.ToString().Length > 8192) { return Results.BadRequest(); }
        string? origin = config["Management:DineBaseUrl"], key = config["Management:DineSigningKey"];
        if (string.IsNullOrEmpty(origin) || string.IsNullOrEmpty(key)) { return Results.StatusCode(503); }
        string path = "/internal" + context.Request.Path + context.Request.QueryString;
        using var request = new HttpRequestMessage(new(context.Request.Method), new Uri(new Uri(origin), path));
        string timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        string message = $"dine-management.read\n{actor}\n{timestamp}\nGET\n{request.RequestUri!.PathAndQuery}";
        if (body is not null)
        {
            message = $"dine-billing.write\n{actor}\n{timestamp}\nPOST\n{request.RequestUri!.PathAndQuery}\n{Convert.ToHexString(SHA256.HashData(body))}";
            request.Content = new ByteArrayContent(body); request.Content.Headers.ContentType = new("application/json");
        }
        request.Headers.Add("X-Dine-Actor", actor); request.Headers.Add("X-Dine-Time", timestamp);
        request.Headers.Add("X-Dine-Signature", Convert.ToHexString(HMACSHA256.HashData(Convert.FromBase64String(key), Encoding.UTF8.GetBytes(message))));
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted); deadline.CancelAfter(TimeSpan.FromSeconds(5));
        try
        {
            using var client = clients.CreateClient("Huzstudio.DineBilling");
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token);
            int status = (int)response.StatusCode;
            if (status is 400 or 404 or 409 or 412 or 428) { return Results.StatusCode(status); }
            bool invoice = context.Request.Path.Value!.EndsWith("/invoice", StringComparison.Ordinal);
            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentType?.MediaType != (invoice ? "application/pdf" : "application/json")) { return Results.StatusCode(503); }
            await using var stream = await response.Content.ReadAsStreamAsync(deadline.Token); using var output = new MemoryStream(); byte[] chunk = new byte[8192]; int count;
            while ((count = await stream.ReadAsync(chunk, deadline.Token)) > 0) { if (output.Length + count > (invoice ? 10 * 1024 * 1024 : 524288)) { return Results.StatusCode(503); } await output.WriteAsync(chunk.AsMemory(0, count), deadline.Token); }
            if (invoice)
            {
                byte[] bytes = output.ToArray(); if (bytes.Length < 5 || !bytes.AsSpan(0, 5).SequenceEqual("%PDF-"u8)) { return Results.StatusCode(503); }
                return Results.File(bytes, "application/pdf", "invoice-" + context.Request.RouteValues["orderId"] + ".pdf");
            }
            return Results.Content(Encoding.UTF8.GetString(output.ToArray()), "application/json", Encoding.UTF8, status);
        }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException or IOException) { return Results.StatusCode(503); }
    }
}

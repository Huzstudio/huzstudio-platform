using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace Huzstudio.Platform.Identity.AdminApi;

/// <summary>Dine operator commands added on top of the support/billing surfaces: domain checks, discounts and bulk notes.</summary>
internal static class DineOperatorEndpoints
{
    internal static void MapDineOperator(this WebApplication app)
    {
        app.MapPost("/admin/v1/dine/businesses/{id:guid}/domain-health/check", async (Guid id, HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, AdminDineClient dine) =>
        {
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            if (!actor.Permissions.Contains(AdminPermissions.DineRead)) { return Results.Forbid(); }
            var reply = await dine.PostAsync(actor.User.Id, "/internal/admin/v1/dine/businesses/" + id + "/domain-health/check", new JsonObject(), context.RequestAborted);
            sessions.Audit(actor.User.Id, "dine_business", id.ToString(), "dine_domain_health_checked", reply.Ok ? "success" : "unavailable"); await database.SaveChangesAsync(context.RequestAborted);
            return reply.ToResult();
        }).RequireAuthorization(AdminPermissions.DineRead).AddEndpointFilter<AdminCsrfFilter>();
        app.MapPost("/admin/v1/dine/bulk/notes", async (HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, IHttpClientFactory clients, IConfiguration config) =>
        {
            JsonObject? input;
            try { input = await context.Request.ReadFromJsonAsync<JsonObject>(context.RequestAborted); } catch (System.Text.Json.JsonException) { return Results.BadRequest(); }
            if (input?["organizationIds"] is not JsonArray ids || ids.Count is < 1 or > 50 || input["text"] is not JsonValue textValue || !textValue.TryGetValue<string>(out var text)
                || text.Trim().Length is < 1 or > 2000 || input["reason"] is not JsonValue reasonValue || !reasonValue.TryGetValue<string>(out var reason) || reason.Trim().Length is < 5 or > 500 || reason.Any(char.IsControl)) { return Results.BadRequest(); }
            var organizations = new List<string>();
            foreach (var node in ids) { if (node is not JsonValue value || !value.TryGetValue<string>(out var item) || !Guid.TryParseExact(item, "D", out _)) { return Results.BadRequest(); } organizations.Add(item); }
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            if (!actor.Permissions.Contains(AdminPermissions.DineSupportRead) || !actor.Permissions.Contains(AdminPermissions.DineContentManage)) { return Results.Forbid(); }
            string? origin = config["Management:DineBaseUrl"], key = config["Management:DineSigningKey"];
            if (string.IsNullOrEmpty(origin) || string.IsNullOrEmpty(key)) { return Results.StatusCode(503); }
            byte[] body = Encoding.UTF8.GetBytes(new JsonObject { ["text"] = text.Trim() }.ToJsonString());
            string encodedReason = Convert.ToBase64String(Encoding.UTF8.GetBytes(reason.Trim()));
            var results = new JsonArray();
            foreach (string organization in organizations.Distinct())
            {
                string command = Guid.NewGuid().ToString();
                using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(new Uri(origin), "/internal/admin/v1/dine/support/" + organization + "/support-notes"));
                string time = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
                string message = $"dine-support.v1\n{actor.User.Id}\n{time}\nPOST\n{request.RequestUri!.PathAndQuery}\n{command}\n{encodedReason}\n{Convert.ToHexString(SHA256.HashData(body))}";
                request.Headers.Add("X-Dine-Actor", actor.User.Id); request.Headers.Add("X-Dine-Time", time); request.Headers.Add("X-Dine-Command", command); request.Headers.Add("X-Dine-Reason", encodedReason);
                request.Headers.Add("X-Dine-Signature", Convert.ToHexString(HMACSHA256.HashData(Convert.FromBase64String(key), Encoding.UTF8.GetBytes(message))));
                request.Content = new ByteArrayContent(body); request.Content.Headers.ContentType = new("application/json");
                int status;
                try
                {
                    using var deadline = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted); deadline.CancelAfter(TimeSpan.FromSeconds(5));
                    using var client = clients.CreateClient("Huzstudio.DineSupport");
                    using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token);
                    status = (int)response.StatusCode;
                }
                catch (Exception error) when (error is HttpRequestException or IOException or OperationCanceledException && !context.RequestAborted.IsCancellationRequested) { status = 503; }
                sessions.Audit(actor.User.Id, "dine_support", organization, "dine_bulk_note", status is >= 200 and < 300 ? "success" : "unavailable");
                results.Add(new JsonObject { ["organizationId"] = organization, ["status"] = status is >= 200 and < 300 ? "created" : status == 404 ? "missing" : "failed" });
            }
            await database.SaveChangesAsync(context.RequestAborted);
            return Results.Ok(new { items = results });
        }).RequireAuthorization(AdminPermissions.DineContentManage).AddEndpointFilter<AdminCsrfFilter>();
    }
}

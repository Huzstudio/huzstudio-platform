using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Huzstudio.Platform.Identity.AdminApi;

internal static class DineManagementEndpoints
{
    internal static void AddDineManagement(this WebApplicationBuilder builder)
    {
        string? address = builder.Configuration["Management:DineBaseUrl"], key = builder.Configuration["Management:DineSigningKey"];
        if (!string.IsNullOrEmpty(key) && Convert.FromBase64String(key).Length < 32) { throw new InvalidOperationException("Dine management requires a separate 32-byte key."); }
        if (!string.IsNullOrEmpty(address) && (!Uri.TryCreate(address, UriKind.Absolute, out var uri) || uri.UserInfo.Length != 0 || uri.AbsolutePath != "/" || uri.Query.Length != 0 || uri.Fragment.Length != 0
            || uri.Scheme != "https" && !(builder.Environment.IsDevelopment() && uri.Scheme == "http" && uri.IsLoopback))) { throw new InvalidOperationException("Dine management requires an HTTPS origin."); }
        builder.Services.AddHttpClient("Huzstudio.DineSupport", client => client.Timeout = TimeSpan.FromSeconds(8)).ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false, ConnectTimeout = TimeSpan.FromSeconds(1), MaxConnectionsPerServer = 2 });
        builder.Logging.AddFilter("System.Net.Http.HttpClient.Huzstudio.DineSupport", LogLevel.None);
        builder.Services.AddHttpClient("Huzstudio.DineManagement", client => client.Timeout = TimeSpan.FromSeconds(3))
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false, ConnectTimeout = TimeSpan.FromSeconds(1), MaxConnectionsPerServer = 4 });
        builder.Logging.AddFilter("System.Net.Http.HttpClient.Huzstudio.DineManagement", LogLevel.None);
        builder.Services.AddHttpClient("Huzstudio.DineBilling", client => client.Timeout = TimeSpan.FromSeconds(5)).ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false, ConnectTimeout = TimeSpan.FromSeconds(1), MaxConnectionsPerServer = 4 });
        builder.Logging.AddFilter("System.Net.Http.HttpClient.Huzstudio.DineBilling", LogLevel.None);
    }
    internal static void MapDineManagement(this WebApplication app)
    {
        foreach (string route in new[] { "businesses", "businesses/{id:guid}", "issues", "visits", "visit-totals", "stats", "businesses/{id:guid}/domain-health" })
        {
            string permission = route is "visits" or "visit-totals" ? AdminPermissions.DineVisitsRead : AdminPermissions.DineRead;
            app.MapGet("/admin/v1/dine/" + route, async (HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, IHttpClientFactory clients, IConfiguration config) =>
            {
                var actor = await sessions.ActorAsync(context);
                if (actor is null) { return Results.Unauthorized(); }
                if (!actor.Permissions.Contains(permission)) { return Results.Forbid(); }
                if (context.Request.QueryString.ToString().Length > 8192) { return Results.BadRequest(); }
                context.Response.Headers.CacheControl = "no-store";
                var result = await ReadAsync(context, actor.User.Id, clients, config);
                sessions.Audit(actor.User.Id, "dine_business", context.Request.RouteValues["id"]?.ToString(), route is "visits" or "visit-totals" ? "dine_visits_read" : "dine_management_read",
                    result is IStatusCodeHttpResult { StatusCode: >= 400 } ? "unavailable" : "success");
                await database.SaveChangesAsync(context.RequestAborted);
                return result;
            }).RequireAuthorization(permission);
        }
    }
    private static async Task<IResult> ReadAsync(HttpContext context, string actor, IHttpClientFactory clients, IConfiguration config)
    {
        string? address = config["Management:DineBaseUrl"], secret = config["Management:DineSigningKey"];
        if (string.IsNullOrEmpty(address) || string.IsNullOrEmpty(secret)) { return Results.StatusCode(503); }
        string path = "/internal" + context.Request.Path + context.Request.QueryString;
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(new Uri(address), path));
        string time = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        string message = $"dine-management.read\n{actor}\n{time}\nGET\n{request.RequestUri!.PathAndQuery}";
        request.Headers.Add("X-Dine-Actor", actor); request.Headers.Add("X-Dine-Time", time);
        request.Headers.Add("X-Dine-Signature", Convert.ToHexString(HMACSHA256.HashData(Convert.FromBase64String(secret), Encoding.UTF8.GetBytes(message))));
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
        deadline.CancelAfter(TimeSpan.FromSeconds(3));
        try
        {
            using var client = clients.CreateClient("Huzstudio.DineManagement");
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token);
            int status = (int)response.StatusCode;
            if (status is 400 or 404) { return Results.StatusCode(status); }
            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentType?.MediaType != "application/json") { return Results.StatusCode(503); }
            await using var stream = await response.Content.ReadAsStreamAsync(deadline.Token);
            using var body = new MemoryStream(); byte[] chunk = new byte[8192]; int count;
            while ((count = await stream.ReadAsync(chunk, deadline.Token)) > 0)
            {
                if (body.Length + count > 524288) { return Results.StatusCode(503); }
                await body.WriteAsync(chunk.AsMemory(0, count), deadline.Token);
            }
            return Results.Content(Encoding.UTF8.GetString(body.ToArray()), "application/json", Encoding.UTF8, status);
        }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException or IOException) { return Results.StatusCode(503); }
    }
}

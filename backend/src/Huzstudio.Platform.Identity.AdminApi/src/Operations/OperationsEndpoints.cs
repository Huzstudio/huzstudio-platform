namespace Huzstudio.Platform.Identity.AdminApi;

internal static class OperationsEndpoints
{
    internal static void AddOperationsQueries(this WebApplicationBuilder builder)
    {
        string? value = builder.Configuration["Operations:GrafanaOrigin"];
        if (!string.IsNullOrWhiteSpace(value) && (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || uri.UserInfo.Length != 0 || uri.AbsolutePath != "/" || uri.Query.Length != 0 || uri.Fragment.Length != 0
            || uri.Scheme != "https" && !(builder.Environment.IsDevelopment() && uri.Scheme == "http" && uri.IsLoopback))) { throw new InvalidOperationException("Grafana origin must be HTTPS (loopback HTTP only in Development)."); }
        if (!builder.Environment.IsDevelopment() && !string.IsNullOrWhiteSpace(value) && string.IsNullOrWhiteSpace(builder.Configuration["Operations:GrafanaReadToken"])) { throw new InvalidOperationException("An explicit read-only Grafana service credential is required."); }
        foreach (var service in builder.Configuration.GetSection("Operations:Services").GetChildren())
        {
            if (!OperationsSelection.KnownService(service.Key) || !Uri.TryCreate(service.Value, UriKind.Absolute, out var endpoint) || endpoint.AbsolutePath != "/" || endpoint.UserInfo.Length != 0 || endpoint.Query.Length != 0 || endpoint.Fragment.Length != 0 || endpoint.Scheme != "https" && !(builder.Environment.IsDevelopment() && endpoint.Scheme == "http" && endpoint.IsLoopback)) { throw new InvalidOperationException("An explicit secure service health origin is required."); }
        }
        builder.Services.AddScoped<OperationsHealthClient>();
        builder.Services.AddHttpClient("Huzstudio.Operations.Health", client => client.Timeout = TimeSpan.FromMilliseconds(400))
         .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false, ConnectTimeout = TimeSpan.FromMilliseconds(300), MaxConnectionsPerServer = 1 });
        builder.Logging.AddFilter("System.Net.Http.HttpClient.Huzstudio.Operations.Health", LogLevel.None);
        builder.Services.AddScoped<OperationsQueryClient>();
        builder.Services.AddHttpClient("Huzstudio.Operations", client => client.Timeout = TimeSpan.FromSeconds(3))
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false, ConnectTimeout = TimeSpan.FromSeconds(1), MaxConnectionsPerServer = 2 });
        builder.Logging.AddFilter("System.Net.Http.HttpClient.Huzstudio.Operations", LogLevel.None);
    }
    internal static void MapOperationsQueries(this WebApplication app)
    {
        app.MapGet("/admin/v1/operations/{kind}", async (string kind, string? service, HttpContext context, OperationsQueryClient client, AdminSessionService sessions, AdminIdentityDbContext database) =>
        {
            var selection = OperationsSelection.Parse(context.Request.Query);
            if (kind is not ("logs" or "requests" or "duration" or "metrics" or "endpoints" or "alerts" or "alert-history" or "health") || selection is null) { return Results.BadRequest(); }
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            var result = kind == "health" ? Results.Ok(await context.RequestServices.GetRequiredService<OperationsHealthClient>().ReadAsync(context.RequestAborted)) : await client.ReadAsync(kind, selection, context.RequestAborted);
            sessions.Audit(actor.User.Id, "operations", service, "operations_" + kind + "_read", result is IStatusCodeHttpResult { StatusCode: >= 400 } ? "unavailable" : "success");
            await database.SaveChangesAsync(context.RequestAborted); return result;
        }).RequireAuthorization(AdminPermissions.OperationsRead);
    }
}

using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.AdminApi;

internal static class AdminNotificationEndpoints
{
    internal static void MapAdminNotifications(this WebApplication app)
    {
        var group = app.MapGroup("/admin/v1/notifications").RequireAuthorization().AddEndpointFilter<AdminCsrfFilter>();
        group.MapGet("/", async (HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database) =>
        {
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            string id = actor.User.Id;
            var items = await database.Notifications.AsNoTracking().Where(row => row.UserId == id).OrderByDescending(row => row.CreatedAt).Take(50)
                .Select(row => new { row.Id, row.Kind, row.Title, row.Link, row.CreatedAt, row.ReadAt }).ToArrayAsync(context.RequestAborted);
            int unread = await database.Notifications.CountAsync(row => row.UserId == id && row.ReadAt == null, context.RequestAborted);
            context.Response.Headers.CacheControl = "no-store";
            return Results.Ok(new { items, unread });
        });
        group.MapPost("/read", async (HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, TimeProvider clock) =>
        {
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            JsonObject? input;
            try { input = await context.Request.ReadFromJsonAsync<JsonObject>(context.RequestAborted); } catch (System.Text.Json.JsonException) { return Results.BadRequest(); }
            string id = actor.User.Id; var now = clock.GetUtcNow();
            var query = database.Notifications.Where(row => row.UserId == id && row.ReadAt == null);
            if (input?["ids"] is JsonArray ids)
            {
                if (ids.Count is < 1 or > 50) { return Results.BadRequest(); }
                var selected = new List<Guid>();
                foreach (var node in ids) { if (node is not JsonValue value || !value.TryGetValue<string>(out var text) || !Guid.TryParse(text, out var parsed)) { return Results.BadRequest(); } selected.Add(parsed); }
                query = query.Where(row => selected.Contains(row.Id));
            }
            else if (input?["all"] is not JsonValue all || !all.TryGetValue<bool>(out bool flag) || !flag) { return Results.BadRequest(); }
            await query.ExecuteUpdateAsync(set => set.SetProperty(row => row.ReadAt, now), context.RequestAborted);
            return Results.NoContent();
        });
    }
}

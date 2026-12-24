using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.AdminApi;

/// <summary>Per-administrator saved list filters and notification preferences; never shared between administrators.</summary>
internal static class AdminWorkspaceEndpoints
{
    internal static readonly string[] Screens = ["users", "audit", "dine-businesses", "billing-subscriptions", "tickets", "mail-messages", "approvals"];
    internal const string AlertEmailKey = "alerts.email";
    internal static void MapAdminWorkspace(this WebApplication app)
    {
        var group = app.MapGroup("/admin/v1").RequireAuthorization().AddEndpointFilter<AdminCsrfFilter>();
        group.MapGet("/saved-views", async (string? screen, HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database) =>
        {
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            if (screen is null || !Screens.Contains(screen)) { return Results.BadRequest(); }
            string id = actor.User.Id;
            return Results.Ok(await database.SavedViews.AsNoTracking().Where(row => row.UserId == id && row.Screen == screen).OrderBy(row => row.Name)
                .Select(row => new { row.Id, row.Screen, row.Name, row.Query, row.CreatedAt }).ToArrayAsync(context.RequestAborted));
        });
        group.MapPost("/saved-views", async (AdminSavedViewRequest request, HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, TimeProvider clock) =>
        {
            if (request.Screen is null || !Screens.Contains(request.Screen) || request.Name is not { Length: >= 1 and <= 80 } || string.IsNullOrWhiteSpace(request.Name) || request.Name.Any(char.IsControl)
                || request.Query is not { Length: <= 2000 } || request.Query.Any(char.IsControl) || request.Query.Contains("cursor=", StringComparison.Ordinal)) { return AdminResults.Invalid("$"); }
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            string id = actor.User.Id;
            if (await database.SavedViews.CountAsync(row => row.UserId == id && row.Screen == request.Screen, context.RequestAborted) >= 20) { return Results.Conflict(); }
            var view = new AdminSavedView { UserId = id, Screen = request.Screen, Name = request.Name.Trim(), Query = request.Query, CreatedAt = clock.GetUtcNow() };
            database.SavedViews.Add(view); await database.SaveChangesAsync(context.RequestAborted);
            return Results.Json(new { id = view.Id }, statusCode: 201);
        });
        group.MapDelete("/saved-views/{id:guid}", async (Guid id, HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database) =>
        {
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            string owner = actor.User.Id;
            return await database.SavedViews.Where(row => row.Id == id && row.UserId == owner).ExecuteDeleteAsync(context.RequestAborted) == 0 ? Results.NotFound() : Results.NoContent();
        });
        group.MapGet("/preferences", async (HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database) =>
        {
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            string id = actor.User.Id;
            var value = await database.Preferences.AsNoTracking().Where(row => row.UserId == id && row.Key == AlertEmailKey).Select(row => row.Value).SingleOrDefaultAsync(context.RequestAborted);
            return Results.Ok(new { alertEmails = value == "on", alertEmailsAvailable = actor.Permissions.Contains(AdminPermissions.OperationsRead) });
        });
        group.MapPut("/preferences", async (HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, TimeProvider clock) =>
        {
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            JsonObject? input; try { input = await context.Request.ReadFromJsonAsync<JsonObject>(context.RequestAborted); } catch (System.Text.Json.JsonException) { return Results.BadRequest(); }
            if (input is null || input.Count != 1 || input["alertEmails"] is not JsonValue flag || !flag.TryGetValue<bool>(out bool enabled)) { return Results.BadRequest(); }
            if (enabled && !actor.Permissions.Contains(AdminPermissions.OperationsRead)) { return Results.Forbid(); }
            string id = actor.User.Id;
            var row = await database.Preferences.SingleOrDefaultAsync(item => item.UserId == id && item.Key == AlertEmailKey, context.RequestAborted);
            if (row is null) { row = new() { UserId = id, Key = AlertEmailKey }; database.Preferences.Add(row); }
            row.Value = enabled ? "on" : "off"; row.UpdatedAt = clock.GetUtcNow();
            sessions.Audit(id, "administrator", id, enabled ? "alert_emails_enabled" : "alert_emails_disabled");
            await database.SaveChangesAsync(context.RequestAborted); return Results.NoContent();
        });
    }
}

using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.AdminApi;

internal static class AdminDunningEndpoints
{
    internal static void MapAdminDunning(this WebApplication app)
    {
        var group = app.MapGroup("/admin/v1/dine/billing/dunning").RequireAuthorization().AddEndpointFilter<AdminCsrfFilter>();
        group.MapGet("/", async (HttpContext context, AdminSessionService sessions, AdminDunningService service, AdminIdentityDbContext database) =>
        {
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            var (settings, row) = await service.SettingsAsync(context.RequestAborted);
            var recent = await database.DunningRecords.AsNoTracking().OrderByDescending(item => item.LastSentAt).Take(50).ToArrayAsync(context.RequestAborted);
            context.Response.Headers.ETag = "\"" + (row?.Version ?? Guid.Empty).ToString("N") + "\"";
            return Results.Ok(new { settings, updatedAt = row?.UpdatedAt, updatedBy = row?.UpdatedBy, recent });
        }).RequireAuthorization(AdminPermissions.DineBillingRead);
        group.MapPut("/", async (AdminDunningSettings input, HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, AdminDunningService service, TimeProvider clock) =>
        {
            if (!input.Valid) { return AdminResults.Invalid("$"); }
            var token = context.RequestAborted;
            await using var transaction = await database.Database.BeginTransactionAsync(token); await AdminSecurityLock.AcquireAsync(database, token);
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            if (!actor.Permissions.Contains(AdminPermissions.DineBillingManage) || input.Enabled && !actor.Permissions.Contains(AdminPermissions.MailSend)) { return Results.Forbid(); }
            var (_, row) = await service.SettingsAsync(token);
            if (AdminResults.Precondition(context, (row?.Version ?? Guid.Empty).ToString("N")) is { } precondition) { return precondition; }
            if (row is null) { row = new() { Key = AdminDunningSettings.Key }; database.Settings.Add(row); }
            row.Value = JsonSerializer.Serialize(input, new JsonSerializerOptions(JsonSerializerDefaults.Web)); row.UpdatedBy = actor.User.Id; row.UpdatedAt = clock.GetUtcNow(); row.Version = Guid.NewGuid();
            sessions.Audit(actor.User.Id, "dine_billing", null, input.Enabled ? "dunning_enabled" : "dunning_disabled");
            await database.SaveChangesAsync(token); await transaction.CommitAsync(token);
            context.Response.Headers.ETag = "\"" + row.Version.ToString("N") + "\""; return Results.NoContent();
        }).RequireAuthorization(AdminPermissions.DineBillingManage);
        group.MapPost("/run", async (HttpContext context, AdminSessionService sessions, AdminDunningService service) =>
        {
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            if (!actor.Permissions.Contains(AdminPermissions.DineBillingManage) || !actor.Permissions.Contains(AdminPermissions.MailSend)) { return Results.Forbid(); }
            var (settings, _) = await service.SettingsAsync(context.RequestAborted);
            var result = await service.RunAsync(actor.User.Id, settings, context.RequestAborted);
            return result.Status == 200 ? Results.Ok(new { organizations = result.Organizations, recipients = result.Recipients }) : Results.StatusCode(result.Status);
        }).RequireAuthorization(AdminPermissions.DineBillingManage);
    }
}

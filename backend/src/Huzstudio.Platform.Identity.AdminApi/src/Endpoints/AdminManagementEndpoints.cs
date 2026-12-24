using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.AdminApi;

internal static class AdminManagementEndpoints
{
    internal static void MapAdminManagement(this WebApplication app)
    {
        var group = app.MapGroup("/admin/v1").RequireAuthorization().AddEndpointFilter<AdminCsrfFilter>();
        group.MapGet("/permissions", () => Results.Ok(AdminPermissions.Catalog)).RequireAuthorization(AdminPermissions.RolesRead).Produces<AdminPermissionDefinition[]>();
        group.MapGet("/capabilities", () => Results.Ok(AdminCapabilities.Catalog)).RequireAuthorization(AdminPermissions.OverviewRead).Produces<AdminCapability[]>();
        group.MapGet("/overview", async (AdminIdentityDbContext database, CancellationToken token) => Results.Ok(new
        {
            administrators = await database.Users.CountAsync(token),
            pendingInvitations = await database.Users.CountAsync(user => !user.EmailConfirmed && !user.Disabled, token),
            disabledAdministrators = await database.Users.CountAsync(user => user.Disabled, token),
            roles = await database.Roles.CountAsync(token),
            activeSessions = await database.Sessions.CountAsync(row => row.RevokedAt == null && row.ExpiresAt > DateTimeOffset.UtcNow && row.LastSeenAt > DateTimeOffset.UtcNow - AdminSecurityPolicy.IdleTimeout, token)
        })).RequireAuthorization(AdminPermissions.OverviewRead).Produces(200);
        group.MapGet("/administrators", async (int? pageSize, string? cursor, HttpContext context, AdminSessionService sessions, AdminQueryService queries) =>
        {
            var actor = await sessions.ActorAsync(context); return actor is null ? Results.Unauthorized() : await queries.AdministratorsAsync(actor, pageSize, cursor, context.RequestAborted);
        }).RequireAuthorization(AdminPermissions.AdministratorsRead).Produces<AdminPage<AdministratorSummary>>().ProducesProblem(400);
        group.MapGet("/administrators/{id:guid}", async (Guid id, HttpContext context, AdminQueryService queries) =>
        {
            var result = await queries.AdministratorAsync(id.ToString(), context.RequestAborted); if (result is null) { return Results.NotFound(); }
            context.Response.Headers.ETag = AdminResults.ETag(result.Version); return Results.Ok(result);
        }).RequireAuthorization(AdminPermissions.AdministratorsRead).Produces<AdministratorSummary>().ProducesProblem(404);
        group.MapPost("/administrators", (InviteAdministratorRequest request, HttpContext context, AdminManagementService management) => management.InviteAsync(request, context))
            .RequireAuthorization(AdminPermissions.AdministratorsManage).Produces<AdminCreatedResponse>(201).ProducesProblem(400).ProducesProblem(403).ProducesProblem(409);
        group.MapPut("/administrators/{id:guid}/roles", (Guid id, UpdateAdministratorRolesRequest request, HttpContext context, AdminManagementService management) => management.SetRolesAsync(id.ToString(), request, context))
            .RequireAuthorization(AdminPermissions.AdministratorsManage).Produces(204).ProducesProblem(403).ProducesProblem(412).ProducesProblem(428);
        group.MapPut("/administrators/{id:guid}/status", (Guid id, UpdateAdministratorStatusRequest request, HttpContext context, AdminManagementService management) => management.SetStatusAsync(id.ToString(), request, context))
            .RequireAuthorization(AdminPermissions.AdministratorsManage).Produces(204).ProducesProblem(403).ProducesProblem(412).ProducesProblem(428);
        group.MapPost("/administrators/{id:guid}/invitations", (Guid id, HttpContext context, AdminManagementService management) => management.ResendInvitationAsync(id.ToString(), context))
            .RequireAuthorization(AdminPermissions.AdministratorsManage).Produces(202).ProducesProblem(403).ProducesProblem(404);
        group.MapGet("/roles", async (int? pageSize, string? cursor, HttpContext context, AdminSessionService sessions, AdminQueryService queries) =>
        {
            var actor = await sessions.ActorAsync(context); return actor is null ? Results.Unauthorized() : await queries.RolesAsync(actor, pageSize, cursor, context.RequestAborted);
        }).RequireAuthorization(AdminPermissions.RolesRead).Produces<AdminPage<AdminRoleSummary>>().ProducesProblem(400);
        group.MapGet("/roles/{id:guid}", async (Guid id, HttpContext context, AdminQueryService queries) =>
        {
            var result = await queries.RoleAsync(id.ToString(), context.RequestAborted); if (result is null) { return Results.NotFound(); }
            context.Response.Headers.ETag = AdminResults.ETag(result.Version); return Results.Ok(result);
        }).RequireAuthorization(AdminPermissions.RolesRead).Produces<AdminRoleSummary>().ProducesProblem(404);
        group.MapPost("/roles", (AdminRoleRequest request, HttpContext context, AdminManagementService management) => management.CreateRoleAsync(request, context))
            .RequireAuthorization(AdminPermissions.RolesManage).Produces<AdminCreatedResponse>(201).ProducesProblem(400).ProducesProblem(403).ProducesProblem(409);
        group.MapPut("/roles/{id:guid}/permissions", (Guid id, AdminRolePermissionsRequest request, HttpContext context, AdminManagementService management) => management.UpdateRoleAsync(id.ToString(), request, context))
            .RequireAuthorization(AdminPermissions.RolesManage).Produces(204).ProducesProblem(403).ProducesProblem(412).ProducesProblem(428);
        group.MapDelete("/roles/{id:guid}", (Guid id, HttpContext context, AdminManagementService management) => management.DeleteRoleAsync(id.ToString(), context))
            .RequireAuthorization(AdminPermissions.RolesManage).Produces(204).ProducesProblem(403).ProducesProblem(409).ProducesProblem(412).ProducesProblem(428);
        group.MapGet("/audit-events", async (int? pageSize, string? cursor, HttpContext context, AdminSessionService sessions, AdminQueryService queries) =>
        {
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            var filter = AdminAuditFilter.Parse(context.Request.Query); if (filter is null) { return AdminResults.Invalid("query"); }
            return await queries.AuditAsync(actor, pageSize, cursor, context.RequestAborted, filter);
        }).RequireAuthorization(AdminPermissions.AuditRead).Produces<AdminPage<AdminAuditEntry>>().ProducesProblem(400);
    }
}

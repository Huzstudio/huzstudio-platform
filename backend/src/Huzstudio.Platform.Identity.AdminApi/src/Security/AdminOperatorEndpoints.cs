using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.AdminApi;

/// <summary>Invitation lifecycle, cross-administrator sessions, audit export and sign-in signals.</summary>
internal static class AdminOperatorEndpoints
{
    internal static void MapAdminOperator(this WebApplication app)
    {
        var group = app.MapGroup("/admin/v1").RequireAuthorization().AddEndpointFilter<AdminCsrfFilter>();
        group.MapGet("/invitations", (HttpContext context, AdminManagementService management) => management.PendingInvitationsAsync(context)).RequireAuthorization(AdminPermissions.AdministratorsRead);
        group.MapDelete("/invitations/{id:guid}", (Guid id, HttpContext context, AdminManagementService management) => management.CancelInvitationAsync(id.ToString(), context))
            .RequireAuthorization(AdminPermissions.AdministratorsManage).Produces(204).ProducesProblem(403).ProducesProblem(409).ProducesProblem(412).ProducesProblem(428);
        group.MapGet("/admin-sessions", async (HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, TimeProvider clock) =>
        {
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            var now = clock.GetUtcNow(); var idle = now - AdminSecurityPolicy.IdleTimeout;
            string? root = await database.Bootstrap.Select(row => row.RootUserId).SingleOrDefaultAsync(context.RequestAborted);
            var rows = await (from session in database.Sessions.AsNoTracking()
                              join user in database.Users.AsNoTracking() on session.UserId equals user.Id
                              where session.RevokedAt == null && session.ExpiresAt > now && session.LastSeenAt > idle
                              orderby session.LastSeenAt descending
                              select new { session.Id, session.UserId, user.Email, user.FirstName, user.LastName, session.CreatedAt, session.LastSeenAt, session.ExpiresAt, elevated = session.ElevatedUntil > now })
                              .Take(200).ToArrayAsync(context.RequestAborted);
            sessions.Audit(actor.User.Id, "session", null, "admin_sessions_read"); await database.SaveChangesAsync(context.RequestAborted);
            return Results.Ok(rows.Select(row => new { row.Id, row.UserId, row.Email, row.FirstName, row.LastName, row.CreatedAt, row.LastSeenAt, row.ExpiresAt, row.elevated, isRoot = row.UserId == root, current = row.Id == actor.SessionId }));
        }).RequireAuthorization(AdminPermissions.SessionsManage);
        group.MapDelete("/admin-sessions/{id:guid}", async (Guid id, HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, TimeProvider clock) =>
        {
            var token = context.RequestAborted;
            await using var transaction = await database.Database.BeginTransactionAsync(token); await AdminSecurityLock.AcquireAsync(database, token);
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            if (!actor.Permissions.Contains(AdminPermissions.SessionsManage)) { return Results.Forbid(); }
            var session = await database.Sessions.SingleOrDefaultAsync(row => row.Id == id && row.RevokedAt == null, token);
            if (session is null) { return Results.NotFound(); }
            bool rootTarget = await database.Bootstrap.AnyAsync(row => row.RootUserId == session.UserId, token);
            // Revoking someone else's session must not let a lower-privileged operator lock out root or a broader administrator.
            if (session.UserId != actor.User.Id && (rootTarget || !actor.IsRoot && !(await sessions.PermissionsAsync(session.UserId, token)).IsSubsetOf(actor.Permissions)))
            {
                sessions.Audit(actor.User.Id, "session", id.ToString(), "admin_session_revoke_denied", "denied"); await database.SaveChangesAsync(token); await transaction.CommitAsync(token); return AdminResults.Denied();
            }
            session.RevokedAt = clock.GetUtcNow(); sessions.Audit(actor.User.Id, "session", id.ToString(), "admin_session_revoked");
            await database.SaveChangesAsync(token); await transaction.CommitAsync(token); return Results.NoContent();
        }).RequireAuthorization(AdminPermissions.SessionsManage).Produces(204).ProducesProblem(403).ProducesProblem(404);
        group.MapGet("/audit-events/export", async (HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, AdminQueryService queries) =>
        {
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            var query = new QueryCollection(context.Request.Query.Where(pair => pair.Key is not ("pageSize" or "cursor")).ToDictionary(pair => pair.Key, pair => pair.Value));
            var filter = AdminAuditFilter.Parse(query); if (filter is null) { return AdminResults.Invalid("query"); }
            var rows = await queries.AuditExportAsync(filter, context.RequestAborted);
            var csv = new StringBuilder("﻿occurredAt,event,outcome,actorId,targetType,targetId\r\n");
            foreach (var row in rows) { csv.Append(string.Join(',', row.OccurredAt.ToString("O", CultureInfo.InvariantCulture), Cell(row.Event), Cell(row.Outcome), Cell(row.ActorId), Cell(row.TargetType), Cell(row.TargetId))).Append("\r\n"); }
            sessions.Audit(actor.User.Id, "audit", null, "audit_exported"); await database.SaveChangesAsync(context.RequestAborted);
            context.Response.Headers.CacheControl = "no-store";
            return Results.File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", "huzstudio-audit-" + DateTimeOffset.UtcNow.ToString("yyyyMMddHHmm", CultureInfo.InvariantCulture) + ".csv");
        }).RequireAuthorization(AdminPermissions.AuditExport);
        group.MapGet("/security/signals", async (HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, PublicDirectoryClient directory, TimeProvider clock) =>
        {
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            var token = context.RequestAborted; var now = clock.GetUtcNow(); var day = now.AddDays(-1); var week = now.AddDays(-7);
            var failures = database.Audit.AsNoTracking().Where(row => row.Event == "login_failed" || row.Event == "mfa_proof_failed" || row.Event == "step_up_failed");
            var top = await failures.Where(row => row.OccurredAt >= week && row.TargetId != null).GroupBy(row => row.TargetId!).Select(group => new { id = group.Key, count = group.Count() })
                .OrderByDescending(row => row.count).Take(5).ToArrayAsync(token);
            var topIds = top.Select(row => row.id).ToArray();
            var emails = await database.Users.AsNoTracking().Where(user => topIds.Contains(user.Id)).ToDictionaryAsync(user => user.Id, user => user.Email, token);
            var admin = new
            {
                failedLast24Hours = await failures.CountAsync(row => row.OccurredAt >= day, token),
                failedLast7Days = await failures.CountAsync(row => row.OccurredAt >= week, token),
                deniedLast24Hours = await database.Audit.CountAsync(row => row.Outcome == "denied" && row.OccurredAt >= day, token),
                lockedAccounts = await database.Users.AsNoTracking().Where(user => user.LockoutEnd > now).Select(user => new { user.Id, user.Email, user.LockoutEnd }).Take(50).ToArrayAsync(token),
                mfaEnabled = await database.Users.CountAsync(user => user.TwoFactorEnabled && user.EmailConfirmed && !user.Disabled, token),
                activeAdministrators = await database.Users.CountAsync(user => user.EmailConfirmed && !user.Disabled, token),
                mostTargeted = top.Select(row => new { row.id, email = emails.GetValueOrDefault(row.id), row.count })
            };
            var reply = AdminServiceReply.From(await directory.SendAsync(actor.User.Id, "public-security.read", HttpMethod.Get, "/internal/admin/v1/security/signals", null, null, null, token));
            sessions.Audit(actor.User.Id, "security", null, "security_signals_read", reply.Ok ? "success" : "unavailable"); await database.SaveChangesAsync(token);
            context.Response.Headers.CacheControl = "no-store";
            return Results.Ok(new { admin, publicUsers = reply.Ok ? reply.Json : null, publicState = reply.Ok ? "available" : "unavailable", checkedAt = now });
        }).RequireAuthorization(AdminPermissions.SecurityRead);
    }
    private static string Cell(string? value)
    {
        if (string.IsNullOrEmpty(value)) { return ""; }
        // Neutralize spreadsheet formula injection and quote CSV metacharacters.
        string safe = value[0] is '=' or '+' or '-' or '@' or '\t' or '\r' ? "'" + value : value;
        return safe.IndexOfAny([',', '"', '\r', '\n']) >= 0 ? "\"" + safe.Replace("\"", "\"\"") + "\"" : safe;
    }
}

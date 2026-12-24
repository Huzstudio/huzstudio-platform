using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Huzstudio.Platform.Identity.AdminApi;

internal sealed class AdminApprovalService(AdminIdentityDbContext database, AdminSessionService sessions, AdminNotifier notifier, AdminManagementService management,
    PublicDirectoryClient directory, TimeProvider clock)
{
    internal async Task<IResult> ListAsync(HttpContext context, string? status)
    {
        var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
        if (status is not (null or "" or "pending" or "decided" or "mine")) { return AdminResults.Invalid("status"); }
        await ExpireAsync(context.RequestAborted);
        var query = database.Approvals.AsNoTracking();
        if (!actor.Permissions.Contains(AdminPermissions.ApprovalsDecide) || status == "mine") { string id = actor.User.Id; query = query.Where(row => row.RequestedBy == id); }
        if (status == "pending") { query = query.Where(row => row.Status == "pending"); }
        else if (status == "decided") { query = query.Where(row => row.Status != "pending"); }
        var rows = await query.OrderByDescending(row => row.RequestedAt).Take(100).ToArrayAsync(context.RequestAborted);
        var people = rows.SelectMany(row => new[] { row.RequestedBy, row.DecidedBy }).Where(id => id is not null).Distinct().ToArray();
        var names = await database.Users.AsNoTracking().Where(user => people.Contains(user.Id)).ToDictionaryAsync(user => user.Id, user => user.Email ?? user.Id, context.RequestAborted);
        context.Response.Headers.CacheControl = "no-store";
        return Results.Ok(new
        {
            items = rows.Select(row => new
            {
                row.Id,
                row.Kind,
                row.TargetType,
                row.TargetId,
                row.Summary,
                row.Reason,
                row.RequestedBy,
                requestedByEmail = names.GetValueOrDefault(row.RequestedBy),
                row.RequestedAt,
                row.ExpiresAt,
                row.Status,
                row.DecidedBy,
                decidedByEmail = row.DecidedBy is null ? null : names.GetValueOrDefault(row.DecidedBy),
                row.DecidedAt,
                row.DecisionNote,
                row.ResultCode,
                version = row.Version.ToString("N"),
                canDecide = row.Status == "pending" && row.RequestedBy != actor.User.Id && actor.Permissions.Contains(AdminPermissions.ApprovalsDecide)
                    && AdminApprovalKinds.Permission(row.Kind) is { } needed && actor.Permissions.Contains(needed),
                canCancel = row.Status == "pending" && row.RequestedBy == actor.User.Id
            })
        });
    }
    internal async Task<IResult> CreateAsync(AdminApprovalCreateRequest request, HttpContext context)
    {
        string? permission = AdminApprovalKinds.Permission(request.Kind);
        if (permission is null || !Guid.TryParse(request.TargetId, out var target) || request.Reason is not { Length: >= 10 and <= 500 } || request.Reason.Any(char.IsControl)) { return AdminResults.Invalid("$"); }
        var token = context.RequestAborted;
        await using var transaction = await database.Database.BeginTransactionAsync(token); await AdminSecurityLock.AcquireAsync(database, token);
        var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
        if (!actor.Permissions.Contains(permission)) { return await DeniedAsync(actor, null, "approval_request_denied", transaction, token); }
        if (AdminStepUp.Require(context, sessions, actor) is { } stepUp) { return stepUp; }
        string id = target.ToString();
        if (request.Kind == AdminApprovalKinds.AdministratorMfaReset)
        {
            var user = await database.Users.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id, token);
            if (user is null) { return Results.NotFound(); }
            if (!user.TwoFactorEnabled || !await management.CanManageAdministratorAsync(actor, id, token)) { return Results.Conflict(); }
        }
        await ExpireAsync(token);
        if (await database.Approvals.AnyAsync(row => row.Kind == request.Kind && row.TargetId == id && row.Status == "pending", token)) { return Results.Conflict(); }
        var now = clock.GetUtcNow();
        var approval = new AdminApprovalRequest
        {
            Kind = request.Kind!,
            TargetType = AdminApprovalKinds.TargetType(request.Kind!),
            TargetId = id,
            Summary = AdminApprovalKinds.Summary(request.Kind!, id),
            Reason = request.Reason.Trim(),
            RequestedBy = actor.User.Id,
            RequestedAt = now,
            ExpiresAt = now + AdminApprovalKinds.Lifetime
        };
        database.Approvals.Add(approval);
        var approvers = (await notifier.RecipientsAsync(AdminPermissions.ApprovalsDecide, token)).Where(user => user != actor.User.Id);
        notifier.Notify(approvers, "approval_requested", "Onay bekleyen işlem: " + approval.Summary, "/approvals");
        sessions.Audit(actor.User.Id, "approval", approval.Id.ToString(), "approval_requested");
        await database.SaveChangesAsync(token); await transaction.CommitAsync(token);
        return Results.Created("/admin/v1/approvals/" + approval.Id, new { id = approval.Id });
    }
    internal async Task<IResult> DecideAsync(Guid id, string decision, AdminApprovalDecisionRequest? request, HttpContext context)
    {
        string? note = request?.Note?.Trim();
        if (note is { Length: > 500 } || note?.Any(char.IsControl) == true || decision == "reject" && note is not { Length: >= 5 }) { return AdminResults.Invalid("note"); }
        var token = context.RequestAborted;
        await using var transaction = await database.Database.BeginTransactionAsync(token); await AdminSecurityLock.AcquireAsync(database, token);
        var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
        var row = await database.Approvals.SingleOrDefaultAsync(item => item.Id == id, token);
        if (row is null) { return Results.NotFound(); }
        if (decision == "cancel")
        {
            if (row.RequestedBy != actor.User.Id) { return await DeniedAsync(actor, id, "approval_cancel_denied", transaction, token); }
        }
        else
        {
            string? permission = AdminApprovalKinds.Permission(row.Kind);
            if (row.RequestedBy == actor.User.Id || permission is null || !actor.Permissions.Contains(AdminPermissions.ApprovalsDecide) || !actor.Permissions.Contains(permission))
            { return await DeniedAsync(actor, id, "approval_decision_denied", transaction, token); }
            if (AdminStepUp.Require(context, sessions, actor) is { } stepUp) { return stepUp; }
        }
        if (context.Request.Headers.IfMatch.Count == 0) { return Results.StatusCode(428); }
        if (context.Request.Headers.IfMatch.ToString() != "\"" + row.Version.ToString("N") + "\"") { return Results.StatusCode(412); }
        var now = clock.GetUtcNow();
        if (row.Status != "pending" || row.ExpiresAt <= now) { return Results.Conflict(); }
        row.DecidedBy = actor.User.Id; row.DecidedAt = now; row.DecisionNote = note; row.Version = Guid.NewGuid();
        if (decision == "approve")
        {
            row.ResultCode = await ExecuteAsync(actor, row, token);
            row.Status = row.ResultCode == "executed" ? "executed" : "failed";
        }
        else { row.Status = decision == "reject" ? "rejected" : "cancelled"; }
        notifier.Notify([row.RequestedBy], "approval_decided", "Onay isteği sonuçlandı (" + row.Status + "): " + row.Summary, "/approvals");
        sessions.Audit(actor.User.Id, "approval", row.Id.ToString(), "approval_" + row.Status, row.Status == "failed" ? "unavailable" : "success");
        await database.SaveChangesAsync(token); await transaction.CommitAsync(token);
        context.Response.Headers.ETag = "\"" + row.Version.ToString("N") + "\"";
        return Results.Ok(new { row.Status, row.ResultCode });
    }
    private async Task<string> ExecuteAsync(AdminActor approver, AdminApprovalRequest row, CancellationToken token)
    {
        if (row.Kind == AdminApprovalKinds.PublicUserDeletion)
        {
            var result = await directory.SendAsync(approver.User.Id, "public-users.delete", HttpMethod.Post, "/internal/admin/v1/users/" + row.TargetId + "/deletion",
                Encoding.UTF8.GetBytes("{\"action\":\"schedule\"}"), null, null, token);
            sessions.Audit(approver.User.Id, "public_user", row.TargetId, "public_deletion_scheduled", result is IStatusCodeHttpResult { StatusCode: >= 400 } ? "rejected" : "success");
            return result switch { IStatusCodeHttpResult { StatusCode: 404 } => "target_missing", IStatusCodeHttpResult { StatusCode: 409 } => "target_conflict", IStatusCodeHttpResult { StatusCode: >= 400 } => "service_unavailable", _ => "executed" };
        }
        if (row.Kind == AdminApprovalKinds.AdministratorMfaReset)
        {
            return await management.ResetMfaAsync(approver, row.TargetId, token);
        }
        return "unsupported";
    }
    private async Task ExpireAsync(CancellationToken token)
    {
        var now = clock.GetUtcNow();
        await database.Approvals.Where(row => row.Status == "pending" && row.ExpiresAt <= now)
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.Status, "expired").SetProperty(row => row.Version, Guid.NewGuid()), token);
    }
    private async Task<IResult> DeniedAsync(AdminActor actor, Guid? id, string action, IDbContextTransaction transaction, CancellationToken token)
    {
        sessions.Audit(actor.User.Id, "approval", id?.ToString(), action, "denied"); await database.SaveChangesAsync(token); await transaction.CommitAsync(token); return AdminResults.Denied();
    }
}

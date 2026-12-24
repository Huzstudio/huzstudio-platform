using Huzstudio.Platform.Identity.Hosting;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Huzstudio.Platform.Identity.AdminApi;

internal sealed class AdminManagementService(AdminIdentityDbContext database, UserManager<AdminUser> users, RoleManager<IdentityRole> roles,
    AdminSessionService sessions, AdminChallengeService challenges, IdentityMfaVault<AdminUser> vault)
{
    internal async Task<bool> CanManageAdministratorAsync(AdminActor actor, string id, CancellationToken token)
    {
        var user = await database.Users.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id, token);
        return user is not null && await CanManageAsync(actor, user, token);
    }
    /// <summary>Executed only by an approved dual-control request inside the caller's locked transaction.</summary>
    internal async Task<string> ResetMfaAsync(AdminActor approver, string id, CancellationToken token)
    {
        var user = await database.Users.SingleOrDefaultAsync(row => row.Id == id, token);
        if (user is null) { return "target_missing"; }
        if (!approver.Permissions.Contains(AdminPermissions.AdministratorsManage) || !await CanManageAsync(approver, user, token)) { return "approver_cannot_manage"; }
        if (!user.TwoFactorEnabled) { return "target_conflict"; }
        await vault.RemoveAsync(user);
        if (!(await users.UpdateSecurityStampAsync(user)).Succeeded) { throw new InvalidOperationException("Administrator MFA reset failed."); }
        await sessions.RevokeAsync(id, token);
        sessions.Audit(approver.User.Id, "administrator", id, "administrator_mfa_reset");
        return "executed";
    }
    internal async Task<IResult> PendingInvitationsAsync(HttpContext context)
    {
        var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
        var rows = await database.Users.AsNoTracking().Where(user => !user.EmailConfirmed && !user.Disabled).OrderByDescending(user => user.CreatedAt).Take(100)
            .Select(user => new { user.Id, user.Email, user.FirstName, user.LastName, user.CreatedAt, user.ConcurrencyStamp }).ToArrayAsync(context.RequestAborted);
        var ids = rows.Select(row => row.Id).ToArray();
        var challenges = await database.Challenges.AsNoTracking().Where(row => ids.Contains(row.UserId) && row.Purpose == "invitation").ToDictionaryAsync(row => row.UserId, row => row.ExpiresAt, context.RequestAborted);
        string? root = await database.Bootstrap.Select(row => row.RootUserId).SingleOrDefaultAsync(context.RequestAborted);
        var now = DateTimeOffset.UtcNow;
        return Results.Ok(rows.Where(row => row.Id != root).Select(row => new
        {
            row.Id,
            row.Email,
            row.FirstName,
            row.LastName,
            row.CreatedAt,
            version = row.ConcurrencyStamp,
            invitationExpiresAt = challenges.TryGetValue(row.Id, out var expires) ? expires : (DateTimeOffset?)null,
            invitationActive = challenges.TryGetValue(row.Id, out var active) && active > now
        }));
    }
    internal async Task<IResult> CancelInvitationAsync(string id, HttpContext context)
    {
        var token = context.RequestAborted; await using var transaction = await database.Database.BeginTransactionAsync(token); await AdminSecurityLock.AcquireAsync(database, token);
        var actor = await sessions.ActorAsync(context); var user = await database.Users.SingleOrDefaultAsync(row => row.Id == id, token);
        if (user is null) { return Results.NotFound(); }
        if (!Allowed(actor, AdminPermissions.AdministratorsManage) || !await CanManageAsync(actor!, user, token)) { return await DeniedAsync(actor, "administrator", id, "invitation_cancel_denied", transaction, token); }
        var precondition = AdminResults.Precondition(context, user.ConcurrencyStamp); if (precondition is not null) { return precondition; }
        // Only never-activated accounts are removed; an accepted invitation is managed through status instead.
        if (user.EmailConfirmed) { return Results.Conflict(); }
        await database.Outbox.Where(row => row.UserId == id).ExecuteDeleteAsync(token);
        database.Users.Remove(user); sessions.Audit(actor!.User.Id, "administrator", id, "invitation_cancelled");
        await database.SaveChangesAsync(token); await transaction.CommitAsync(token); return Results.NoContent();
    }
    internal async Task<IResult> InviteAsync(InviteAdministratorRequest request, HttpContext context)
    {
        if (!AdminInput.Email(request.Email) || !AdminInput.Name(request.FirstName) || !AdminInput.Name(request.LastName) || !AdminInput.RoleIds(request.RoleIds)) { return AdminResults.Invalid("$"); }
        var token = context.RequestAborted;
        await using var transaction = await database.Database.BeginTransactionAsync(token); await AdminSecurityLock.AcquireAsync(database, token);
        var actor = await sessions.ActorAsync(context);
        if (!Allowed(actor, AdminPermissions.AdministratorsManage) || !await CanAssignAsync(actor!, request.RoleIds!, token)) { return await DeniedAsync(actor, "administrator", null, "administrator_invitation_denied", transaction, token); }
        if (await users.FindByEmailAsync(request.Email!.Trim()) is not null) { return Results.Conflict(); }
        var user = new AdminUser { Email = request.Email.Trim(), UserName = request.Email.Trim(), FirstName = request.FirstName!.Trim(), LastName = request.LastName!.Trim() };
        try
        {
            if (!(await users.CreateAsync(user)).Succeeded) { return AdminResults.Invalid("email"); }
            foreach (string role in request.RoleIds!) { database.UserRoles.Add(new() { UserId = user.Id, RoleId = role }); }
            sessions.Audit(actor!.User.Id, "administrator", user.Id, "administrator_invited");
            await challenges.QueueInvitationAsync(user, true, token); await database.SaveChangesAsync(token); await transaction.CommitAsync(token);
            return Results.Created("/admin/v1/administrators/" + user.Id, new AdminCreatedResponse(user.Id));
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }) { return Results.Conflict(); }
    }
    internal async Task<IResult> SetRolesAsync(string id, UpdateAdministratorRolesRequest request, HttpContext context)
    {
        if (!AdminInput.RoleIds(request.RoleIds)) { return AdminResults.Invalid("roleIds"); }
        var token = context.RequestAborted; await using var transaction = await database.Database.BeginTransactionAsync(token); await AdminSecurityLock.AcquireAsync(database, token);
        var actor = await sessions.ActorAsync(context); var user = await database.Users.SingleOrDefaultAsync(user => user.Id == id, token);
        if (user is null) { return Results.NotFound(); }
        if (!Allowed(actor, AdminPermissions.AdministratorsManage) || !await CanManageAsync(actor!, user, token) || !await CanAssignAsync(actor!, request.RoleIds!, token)) { return await DeniedAsync(actor, "administrator", id, "administrator_roles_change_denied", transaction, token); }
        var precondition = AdminResults.Precondition(context, user.ConcurrencyStamp); if (precondition is not null) { return precondition; }
        await database.UserRoles.Where(row => row.UserId == id).ExecuteDeleteAsync(token);
        foreach (string role in request.RoleIds!) { database.UserRoles.Add(new() { UserId = id, RoleId = role }); }
        if (!(await users.UpdateSecurityStampAsync(user)).Succeeded) { throw new InvalidOperationException("Administrator role update failed."); }
        await sessions.RevokeAsync(id, token); await challenges.QueueInvitationAsync(user, true, token);
        sessions.Audit(actor!.User.Id, "administrator", id, "administrator_roles_changed"); await database.SaveChangesAsync(token); await transaction.CommitAsync(token);
        context.Response.Headers.ETag = AdminResults.ETag(user.ConcurrencyStamp); return Results.NoContent();
    }
    internal async Task<IResult> SetStatusAsync(string id, UpdateAdministratorStatusRequest request, HttpContext context)
    {
        if (request.Disabled is null) { return AdminResults.Invalid("disabled"); }
        var token = context.RequestAborted; await using var transaction = await database.Database.BeginTransactionAsync(token); await AdminSecurityLock.AcquireAsync(database, token);
        var actor = await sessions.ActorAsync(context); var user = await database.Users.SingleOrDefaultAsync(user => user.Id == id, token);
        if (user is null) { return Results.NotFound(); }
        if (!Allowed(actor, AdminPermissions.AdministratorsManage) || !await CanManageAsync(actor!, user, token)) { return await DeniedAsync(actor, "administrator", id, "administrator_change_denied", transaction, token); }
        var precondition = AdminResults.Precondition(context, user.ConcurrencyStamp); if (precondition is not null) { return precondition; }
        user.Disabled = request.Disabled.Value;
        if (!(await users.UpdateSecurityStampAsync(user)).Succeeded) { throw new InvalidOperationException("Administrator status update failed."); }
        await sessions.RevokeAsync(id, token); await database.Challenges.Where(row => row.UserId == id).ExecuteDeleteAsync(token);
        await database.Outbox.Where(row => row.UserId == id && row.DeliveredAt == null).ExecuteDeleteAsync(token);
        if (!user.Disabled) { await challenges.QueueInvitationAsync(user, true, token); }
        sessions.Audit(actor!.User.Id, "administrator", id, user.Disabled ? "administrator_disabled" : "administrator_enabled");
        await database.SaveChangesAsync(token); await transaction.CommitAsync(token); context.Response.Headers.ETag = AdminResults.ETag(user.ConcurrencyStamp); return Results.NoContent();
    }
    internal async Task<IResult> ResendInvitationAsync(string id, HttpContext context)
    {
        var token = context.RequestAborted; await using var transaction = await database.Database.BeginTransactionAsync(token); await AdminSecurityLock.AcquireAsync(database, token);
        var actor = await sessions.ActorAsync(context); var user = await database.Users.SingleOrDefaultAsync(user => user.Id == id, token);
        if (user is null) { return Results.NotFound(); }
        // Root may renew its own pending invitation through CLI only; there is no signed-in pending root.
        if (!Allowed(actor, AdminPermissions.AdministratorsManage) || !await CanManageAsync(actor!, user, token)) { return await DeniedAsync(actor, "administrator", id, "administrator_change_denied", transaction, token); }
        await challenges.QueueInvitationAsync(user, false, token); sessions.Audit(actor!.User.Id, "administrator", id, "invitation_renewal_requested");
        await database.SaveChangesAsync(token); await transaction.CommitAsync(token); return Results.StatusCode(202);
    }
    internal async Task<IResult> CreateRoleAsync(AdminRoleRequest request, HttpContext context)
    {
        if (!AdminInput.RoleName(request.Name) || !AdminInput.Description(request.Description) || !AdminInput.Permissions(request.Permissions)) { return AdminResults.Invalid("$"); }
        var token = context.RequestAborted; await using var transaction = await database.Database.BeginTransactionAsync(token); await AdminSecurityLock.AcquireAsync(database, token);
        var actor = await sessions.ActorAsync(context);
        if (!Allowed(actor, AdminPermissions.RolesManage) || !request.Permissions!.All(actor!.Permissions.Contains)) { return await DeniedAsync(actor, "role", null, "role_creation_denied", transaction, token); }
        if (await roles.RoleExistsAsync(request.Name!)) { return Results.Conflict(); }
        var role = new IdentityRole(request.Name!);
        if (!(await roles.CreateAsync(role)).Succeeded) { return AdminResults.Invalid("name"); }
        database.RoleDefinitions.Add(new() { RoleId = role.Id, Description = request.Description! });
        foreach (string permission in request.Permissions!) { database.RoleClaims.Add(new() { RoleId = role.Id, ClaimType = AdminPermissions.ClaimType, ClaimValue = permission }); }
        sessions.Audit(actor!.User.Id, "role", role.Id, "role_created"); await database.SaveChangesAsync(token); await transaction.CommitAsync(token);
        context.Response.Headers.ETag = AdminResults.ETag(role.ConcurrencyStamp); return Results.Created("/admin/v1/roles/" + role.Id, new AdminCreatedResponse(role.Id));
    }
    internal async Task<IResult> UpdateRoleAsync(string id, AdminRolePermissionsRequest request, HttpContext context)
    {
        if (!AdminInput.Description(request.Description) || !AdminInput.Permissions(request.Permissions)) { return AdminResults.Invalid("$"); }
        var token = context.RequestAborted; await using var transaction = await database.Database.BeginTransactionAsync(token); await AdminSecurityLock.AcquireAsync(database, token);
        var actor = await sessions.ActorAsync(context); var role = await database.Roles.SingleOrDefaultAsync(role => role.Id == id, token);
        var definition = await database.RoleDefinitions.SingleOrDefaultAsync(row => row.RoleId == id, token);
        if (role is null || definition is null) { return Results.NotFound(); }
        var current = await RolePermissionsAsync(id, token);
        if (!Allowed(actor, AdminPermissions.RolesManage) || definition.IsBuiltIn || !current.IsSubsetOf(actor!.Permissions) || !request.Permissions!.All(actor.Permissions.Contains)
            || await database.UserRoles.AnyAsync(row => row.UserId == actor.User.Id && row.RoleId == id, token)) { return await DeniedAsync(actor, "role", id, "role_permissions_change_denied", transaction, token); }
        var precondition = AdminResults.Precondition(context, role.ConcurrencyStamp); if (precondition is not null) { return precondition; }
        await database.RoleClaims.Where(row => row.RoleId == id && row.ClaimType == AdminPermissions.ClaimType).ExecuteDeleteAsync(token);
        foreach (string permission in request.Permissions!) { database.RoleClaims.Add(new() { RoleId = id, ClaimType = AdminPermissions.ClaimType, ClaimValue = permission }); }
        definition.Description = request.Description!; role.ConcurrencyStamp = Guid.NewGuid().ToString();
        await database.Sessions.Where(row => row.RevokedAt == null && database.UserRoles.Any(link => link.UserId == row.UserId && link.RoleId == id))
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.RevokedAt, DateTimeOffset.UtcNow), token);
        sessions.Audit(actor.User.Id, "role", id, "role_permissions_changed"); await database.SaveChangesAsync(token); await transaction.CommitAsync(token);
        context.Response.Headers.ETag = AdminResults.ETag(role.ConcurrencyStamp); return Results.NoContent();
    }
    internal async Task<IResult> DeleteRoleAsync(string id, HttpContext context)
    {
        var token = context.RequestAborted; await using var transaction = await database.Database.BeginTransactionAsync(token); await AdminSecurityLock.AcquireAsync(database, token);
        var actor = await sessions.ActorAsync(context); var role = await database.Roles.SingleOrDefaultAsync(role => role.Id == id, token);
        var definition = await database.RoleDefinitions.SingleOrDefaultAsync(row => row.RoleId == id, token);
        if (role is null || definition is null) { return Results.NotFound(); }
        if (!Allowed(actor, AdminPermissions.RolesManage) || definition.IsBuiltIn || !(await RolePermissionsAsync(id, token)).IsSubsetOf(actor!.Permissions)) { return await DeniedAsync(actor, "role", id, "role_deletion_denied", transaction, token); }
        var precondition = AdminResults.Precondition(context, role.ConcurrencyStamp); if (precondition is not null) { return precondition; }
        if (await database.UserRoles.AnyAsync(row => row.RoleId == id, token)) { return Results.Conflict(); }
        database.Roles.Remove(role); sessions.Audit(actor!.User.Id, "role", id, "role_deleted"); await database.SaveChangesAsync(token); await transaction.CommitAsync(token); return Results.NoContent();
    }
    private async Task<IResult> DeniedAsync(AdminActor? actor, string kind, string? id, string action, IDbContextTransaction transaction, CancellationToken token)
    {
        sessions.Audit(actor?.User.Id, kind, id, action, "denied"); await database.SaveChangesAsync(token); await transaction.CommitAsync(token); return AdminResults.Denied();
    }
    private async Task<bool> CanManageAsync(AdminActor actor, AdminUser target, CancellationToken token) => target.Id != actor.User.Id
        && !await database.Bootstrap.AnyAsync(row => row.RootUserId == target.Id, token) && (actor.IsRoot || (await sessions.PermissionsAsync(target.Id, token)).IsSubsetOf(actor.Permissions));
    private async Task<bool> CanAssignAsync(AdminActor actor, string[] ids, CancellationToken token)
    {
        if (ids.Contains(AdminSecurityPolicy.RootRole, StringComparer.Ordinal) || await database.RoleDefinitions.CountAsync(row => ids.Contains(row.RoleId), token) != ids.Length) { return false; }
        var assigned = await database.RoleClaims.Where(row => ids.Contains(row.RoleId) && row.ClaimType == AdminPermissions.ClaimType).Select(row => row.ClaimValue!).ToArrayAsync(token);
        return assigned.All(actor.Permissions.Contains);
    }
    private async Task<HashSet<string>> RolePermissionsAsync(string id, CancellationToken token) => (await database.RoleClaims.Where(row => row.RoleId == id && row.ClaimType == AdminPermissions.ClaimType)
        .Select(row => row.ClaimValue!).ToArrayAsync(token)).ToHashSet(StringComparer.Ordinal);
    private static bool Allowed(AdminActor? actor, string permission) => actor is not null && actor.Permissions.Contains(permission);
}

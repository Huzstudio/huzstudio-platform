using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.AdminApi;

internal sealed class AdminQueryService(AdminIdentityDbContext database, AdminCursorCodec cursors)
{
    internal async Task<AdministratorSummary?> AdministratorAsync(string id, CancellationToken token)
    {
        var user = await database.Users.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id, token); if (user is null) { return null; }
        string[] roles = await database.UserRoles.Where(row => row.UserId == id).OrderBy(row => row.RoleId).Select(row => row.RoleId).ToArrayAsync(token);
        bool root = await database.Bootstrap.AnyAsync(row => row.RootUserId == id, token); return Summary(user, roles, root);
    }
    internal async Task<IResult> AdministratorsAsync(AdminActor actor, int? pageSize, string? cursor, CancellationToken token)
    {
        int size = pageSize ?? 25; if (size is < 1 or > 100 || !cursors.TryDecode(cursor, "administrators", actor.User.Id, out var after)) { return AdminResults.Invalid("cursor"); }
        var query = database.Users.AsNoTracking();
        if (after is not null) { query = query.Where(row => EF.Functions.GreaterThan(ValueTuple.Create(row.CreatedAt, row.Id), ValueTuple.Create(after.Time, after.Id))); }
        var rows = await query.OrderBy(row => row.CreatedAt).ThenBy(row => row.Id).Take(size + 1).ToListAsync(token);
        bool more = rows.Count > size; var selected = rows.Take(size).ToArray(); var ids = selected.Select(row => row.Id).ToArray();
        var memberships = await database.UserRoles.AsNoTracking().Where(row => ids.Contains(row.UserId)).ToArrayAsync(token);
        string? root = await database.Bootstrap.Select(row => row.RootUserId).SingleOrDefaultAsync(token);
        return Results.Ok(new AdminPage<AdministratorSummary>(selected.Select(user => Summary(user, memberships.Where(row => row.UserId == user.Id).Select(row => row.RoleId).Order().ToArray(), user.Id == root)).ToArray(),
            more ? cursors.Encode("administrators", actor.User.Id, selected[^1].CreatedAt, selected[^1].Id) : null));
    }
    internal async Task<IResult> RolesAsync(AdminActor actor, int? pageSize, string? cursor, CancellationToken token)
    {
        int size = pageSize ?? 25; if (size is < 1 or > 100 || !cursors.TryDecode(cursor, "roles", actor.User.Id, out var after)) { return AdminResults.Invalid("cursor"); }
        var query = database.RoleDefinitions.AsNoTracking();
        if (after is not null) { query = query.Where(row => EF.Functions.GreaterThan(ValueTuple.Create(row.CreatedAt, row.RoleId), ValueTuple.Create(after.Time, after.Id))); }
        var rows = await query.OrderBy(row => row.CreatedAt).ThenBy(row => row.RoleId).Take(size + 1).ToListAsync(token);
        bool more = rows.Count > size; var selected = rows.Take(size).ToArray(); var ids = selected.Select(row => row.RoleId).ToArray();
        var roles = await database.Roles.AsNoTracking().Where(row => ids.Contains(row.Id)).ToDictionaryAsync(row => row.Id, token);
        var claims = await database.RoleClaims.AsNoTracking().Where(row => ids.Contains(row.RoleId) && row.ClaimType == AdminPermissions.ClaimType).ToArrayAsync(token);
        return Results.Ok(new AdminPage<AdminRoleSummary>(selected.Select(row => new AdminRoleSummary(row.RoleId, roles[row.RoleId].Name!, row.Description, row.IsBuiltIn,
            claims.Where(claim => claim.RoleId == row.RoleId).Select(claim => claim.ClaimValue!).Order().ToArray(), roles[row.RoleId].ConcurrencyStamp!)).ToArray(),
            more ? cursors.Encode("roles", actor.User.Id, selected[^1].CreatedAt, selected[^1].RoleId) : null));
    }
    internal async Task<AdminRoleSummary?> RoleAsync(string id, CancellationToken token)
    {
        var role = await database.Roles.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id, token);
        var metadata = await database.RoleDefinitions.AsNoTracking().SingleOrDefaultAsync(row => row.RoleId == id, token);
        if (role is null || metadata is null) { return null; }
        var permissions = await database.RoleClaims.Where(row => row.RoleId == id && row.ClaimType == AdminPermissions.ClaimType).OrderBy(row => row.ClaimValue).Select(row => row.ClaimValue!).ToArrayAsync(token);
        return new(role.Id, role.Name!, metadata.Description, metadata.IsBuiltIn, permissions, role.ConcurrencyStamp!);
    }
    internal async Task<IResult> AuditAsync(AdminActor actor, int? pageSize, string? cursor, CancellationToken token, AdminAuditFilter? filter = null)
    {
        filter ??= new(null, null, null, null, null, null, null, true);
        string kind = filter == new AdminAuditFilter(null, null, null, null, null, null, null, false) ? "audit" : filter.CursorKind;
        int size = pageSize ?? 25; if (size is < 1 or > 100 || !cursors.TryDecode(cursor, kind, actor.User.Id, out var after)) { return AdminResults.Invalid("cursor"); }
        var query = filter.Apply(database.Audit.AsNoTracking());
        if (after is not null)
        {
            var id = Guid.Parse(after.Id);
            query = filter.Newest ? query.Where(row => EF.Functions.LessThan(ValueTuple.Create(row.OccurredAt, row.Id), ValueTuple.Create(after.Time, id)))
                : query.Where(row => EF.Functions.GreaterThan(ValueTuple.Create(row.OccurredAt, row.Id), ValueTuple.Create(after.Time, id)));
        }
        var ordered = filter.Newest ? query.OrderByDescending(row => row.OccurredAt).ThenByDescending(row => row.Id) : query.OrderBy(row => row.OccurredAt).ThenBy(row => row.Id);
        var rows = await ordered.Take(size + 1).ToListAsync(token);
        bool more = rows.Count > size; var selected = rows.Take(size).ToArray();
        return Results.Ok(new AdminPage<AdminAuditEntry>(selected, more ? cursors.Encode(kind, actor.User.Id, selected[^1].OccurredAt, selected[^1].Id.ToString()) : null));
    }
    internal async Task<AdminAuditEntry[]> AuditExportAsync(AdminAuditFilter filter, CancellationToken token) =>
        await filter.Apply(database.Audit.AsNoTracking()).OrderByDescending(row => row.OccurredAt).ThenByDescending(row => row.Id).Take(10000).ToArrayAsync(token);
    private static AdministratorSummary Summary(AdminUser user, string[] roles, bool root) => new(user.Id, user.Email, user.FirstName, user.LastName, root, user.Disabled, user.EmailConfirmed, roles, user.CreatedAt, user.ConcurrencyStamp!);
}

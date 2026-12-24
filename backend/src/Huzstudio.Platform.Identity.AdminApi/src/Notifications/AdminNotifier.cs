using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.AdminApi;

/// <summary>Queues in-panel notifications in the caller's unit of work; the caller saves and commits.</summary>
internal sealed class AdminNotifier(AdminIdentityDbContext database, TimeProvider clock)
{
    /// <summary>Active administrators holding the permission (root always qualifies).</summary>
    internal async Task<string[]> RecipientsAsync(string permission, CancellationToken token)
    {
        string? root = await database.Bootstrap.Select(row => row.RootUserId).SingleOrDefaultAsync(token);
        var holders = await database.UserRoles.Where(link => database.RoleClaims.Any(claim => claim.RoleId == link.RoleId && claim.ClaimType == AdminPermissions.ClaimType && claim.ClaimValue == permission))
            .Select(link => link.UserId).Distinct().ToArrayAsync(token);
        var candidates = holders.Append(root).Where(id => id is not null).Select(id => id!).Distinct().ToArray();
        return await database.Users.Where(user => candidates.Contains(user.Id) && user.EmailConfirmed && !user.Disabled).Select(user => user.Id).Take(200).ToArrayAsync(token);
    }
    internal void Notify(IEnumerable<string> userIds, string kind, string title, string? link)
    {
        var now = clock.GetUtcNow();
        foreach (string id in userIds.Distinct()) { database.Notifications.Add(new() { UserId = id, Kind = kind, Title = title.Length > 200 ? title[..200] : title, Link = link, CreatedAt = now }); }
    }
}

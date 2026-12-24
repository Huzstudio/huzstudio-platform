namespace Huzstudio.Platform.Identity.AdminApi;

internal sealed record AdminActor(AdminUser User, Guid SessionId, bool IsRoot, HashSet<string> Permissions, DateTimeOffset? ElevatedUntil = null)
{
    public override string ToString() => nameof(AdminActor);
}

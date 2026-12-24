namespace Huzstudio.Platform.Identity.AdminApi;

public sealed record AdminRoleRequest(string? Name, string? Description, string[]? Permissions)
{
    public override string ToString() => nameof(AdminRoleRequest);
}

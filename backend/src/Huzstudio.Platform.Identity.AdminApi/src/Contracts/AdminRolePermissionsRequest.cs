namespace Huzstudio.Platform.Identity.AdminApi;

public sealed record AdminRolePermissionsRequest(string? Description, string[]? Permissions)
{
    public override string ToString() => nameof(AdminRolePermissionsRequest);
}

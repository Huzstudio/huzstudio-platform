namespace Huzstudio.Platform.Identity.AdminApi;

public sealed record UpdateAdministratorRolesRequest(string[]? RoleIds)
{
    public override string ToString() => nameof(UpdateAdministratorRolesRequest);
}

namespace Huzstudio.Platform.Identity.AdminApi;

public sealed record InviteAdministratorRequest(string? Email, string? FirstName, string? LastName, string[]? RoleIds)
{
    public override string ToString() => nameof(InviteAdministratorRequest);
}

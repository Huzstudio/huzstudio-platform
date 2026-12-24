namespace Huzstudio.Platform.Identity.AdminApi;

public sealed record AdministratorSummary(string Id, string? Email, string FirstName, string LastName, bool IsRoot, bool Disabled, bool EmailConfirmed, string[] RoleIds, DateTimeOffset CreatedAt, string Version)
{
    public override string ToString() => nameof(AdministratorSummary);
}

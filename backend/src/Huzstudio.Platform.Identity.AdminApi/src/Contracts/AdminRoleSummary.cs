namespace Huzstudio.Platform.Identity.AdminApi;

public sealed record AdminRoleSummary(string Id, string Name, string Description, bool IsBuiltIn, string[] Permissions, string Version)
{
    public override string ToString() => nameof(AdminRoleSummary);
}

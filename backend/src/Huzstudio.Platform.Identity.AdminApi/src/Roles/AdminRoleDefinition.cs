namespace Huzstudio.Platform.Identity.AdminApi;

public sealed class AdminRoleDefinition
{
    public string RoleId { get; set; } = "";
    public string Description { get; set; } = "";
    public bool IsBuiltIn { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

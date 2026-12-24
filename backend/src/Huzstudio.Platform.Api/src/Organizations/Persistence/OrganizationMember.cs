namespace Huzstudio.Platform.Api;

public sealed class OrganizationMember
{
    public Guid OrganizationId { get; set; }
    public string UserId { get; set; } = "";
    public string Role { get; set; } = "Member";
}

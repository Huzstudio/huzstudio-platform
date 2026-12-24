namespace Huzstudio.Platform.Api;

public sealed class DineOrganizationProvision
{
    public string Subject { get; set; } = "";
    public Guid RequestId { get; set; }
    public Guid OrganizationId { get; set; }
    public string RequestHash { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

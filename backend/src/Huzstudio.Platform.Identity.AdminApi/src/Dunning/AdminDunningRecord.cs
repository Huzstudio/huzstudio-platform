namespace Huzstudio.Platform.Identity.AdminApi;

public sealed class AdminDunningRecord
{
    public Guid OrganizationId { get; set; }
    public DateTimeOffset LastSentAt { get; set; }
    public int Count { get; set; }
}

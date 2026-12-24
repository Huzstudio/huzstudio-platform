namespace Huzstudio.Platform.Identity.AdminApi;

public sealed class AdminAuditEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string? ActorId { get; set; }
    public string TargetType { get; set; } = "";
    public string? TargetId { get; set; }
    public string Event { get; set; } = "";
    public string Outcome { get; set; } = "success";
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
}

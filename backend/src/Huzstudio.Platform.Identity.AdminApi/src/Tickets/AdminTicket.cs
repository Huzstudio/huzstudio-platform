namespace Huzstudio.Platform.Identity.AdminApi;

public sealed class AdminTicket
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Subject { get; set; } = "";
    public string Status { get; set; } = "open";
    public string Priority { get; set; } = "normal";
    public string? AssigneeId { get; set; }
    public string TargetType { get; set; } = "none";
    public string? TargetId { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset DueAt { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
}

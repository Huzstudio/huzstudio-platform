namespace Huzstudio.Platform.Identity.AdminApi;

/// <summary>Dual-control request; the requester can never decide it and execution happens only on approval.</summary>
public sealed class AdminApprovalRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Kind { get; set; } = "";
    public string TargetType { get; set; } = "";
    public string TargetId { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Reason { get; set; } = "";
    public string RequestedBy { get; set; } = "";
    public DateTimeOffset RequestedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public string Status { get; set; } = "pending";
    public string? DecidedBy { get; set; }
    public DateTimeOffset? DecidedAt { get; set; }
    public string? DecisionNote { get; set; }
    public string? ResultCode { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
}

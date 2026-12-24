namespace Huzstudio.Platform.Identity.AdminApi;

public sealed record AdminTicketRequest(string? Subject, string? Priority, string? TargetType, string? TargetId, string[]? TargetIds, string? AssigneeId, string? Body, string? Status)
{
    public override string ToString() => nameof(AdminTicketRequest);
}

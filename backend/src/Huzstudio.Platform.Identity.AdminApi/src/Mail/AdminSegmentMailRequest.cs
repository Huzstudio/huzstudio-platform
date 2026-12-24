namespace Huzstudio.Platform.Identity.AdminApi;

public sealed record AdminSegmentMailRequest(Guid RequestId, string? Segment, string[]? OrganizationIds, string? Subject, string? Body, Guid? TemplateId, string? Category, DateTimeOffset? ScheduledAt)
{
    public override string ToString() => nameof(AdminSegmentMailRequest);
}

namespace Huzstudio.Platform.Identity.AdminApi;

public sealed record AdminApprovalDecisionRequest(string? Note)
{
    public override string ToString() => nameof(AdminApprovalDecisionRequest);
}

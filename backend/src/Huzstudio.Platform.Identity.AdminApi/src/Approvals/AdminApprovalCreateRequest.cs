namespace Huzstudio.Platform.Identity.AdminApi;

public sealed record AdminApprovalCreateRequest(string? Kind, string? TargetId, string? Reason)
{
    public override string ToString() => nameof(AdminApprovalCreateRequest);
}

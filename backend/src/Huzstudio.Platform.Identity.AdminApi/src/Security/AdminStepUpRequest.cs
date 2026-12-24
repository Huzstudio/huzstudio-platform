namespace Huzstudio.Platform.Identity.AdminApi;

public sealed record AdminStepUpRequest(string? CurrentPassword, string? Code, string? RecoveryCode)
{
    public override string ToString() => nameof(AdminStepUpRequest);
}

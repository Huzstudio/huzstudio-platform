namespace Huzstudio.Platform.Identity.AdminApi;

public sealed record AdminPasswordResetRequest(string? Email)
{
    public override string ToString() => nameof(AdminPasswordResetRequest);
}

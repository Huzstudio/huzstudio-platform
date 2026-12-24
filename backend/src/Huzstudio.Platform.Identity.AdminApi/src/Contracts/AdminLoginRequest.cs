namespace Huzstudio.Platform.Identity.AdminApi;

public sealed record AdminLoginRequest(string? Email, string? Password, string? TwoFactorCode = null, string? RecoveryCode = null)
{
    public override string ToString() => nameof(AdminLoginRequest);
}

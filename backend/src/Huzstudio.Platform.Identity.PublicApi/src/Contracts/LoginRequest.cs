namespace Huzstudio.Platform.Identity.PublicApi;

public sealed record LoginRequest(string? Email, string? Password, string? TwoFactorCode = null, string? RecoveryCode = null)
{
    public override string ToString() => nameof(LoginRequest);
}

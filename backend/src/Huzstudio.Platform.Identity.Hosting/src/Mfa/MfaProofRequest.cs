namespace Huzstudio.Platform.Identity.Hosting;

public sealed record MfaProofRequest(string? CurrentPassword, string? Code = null, string? RecoveryCode = null)
{
    public override string ToString() => nameof(MfaProofRequest);
}

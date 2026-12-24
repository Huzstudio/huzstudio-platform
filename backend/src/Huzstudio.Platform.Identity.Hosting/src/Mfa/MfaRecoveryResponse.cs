namespace Huzstudio.Platform.Identity.Hosting;

public sealed record MfaRecoveryResponse(string[] RecoveryCodes)
{
    public override string ToString() => nameof(MfaRecoveryResponse);
}

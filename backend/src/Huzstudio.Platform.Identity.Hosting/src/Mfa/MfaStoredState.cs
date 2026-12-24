namespace Huzstudio.Platform.Identity.Hosting;

internal sealed record MfaStoredState(string Secret, DateTimeOffset? SetupExpiresAt, long LastStep, string[] RecoveryHashes)
{
    public override string ToString() => nameof(MfaStoredState);
}

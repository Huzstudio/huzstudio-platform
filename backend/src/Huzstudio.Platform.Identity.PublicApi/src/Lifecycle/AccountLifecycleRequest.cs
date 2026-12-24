namespace Huzstudio.Platform.Identity.PublicApi;

public sealed record AccountLifecycleRequest(string? CurrentPassword, string? Code = null, string? RecoveryCode = null)
{
    public override string ToString() => nameof(AccountLifecycleRequest);
}

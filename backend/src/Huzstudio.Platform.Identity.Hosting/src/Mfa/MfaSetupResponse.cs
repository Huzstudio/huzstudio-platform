namespace Huzstudio.Platform.Identity.Hosting;

public sealed record MfaSetupResponse(string SharedKey, string AuthenticatorUri, DateTimeOffset ExpiresAt)
{
    public override string ToString() => nameof(MfaSetupResponse);
}

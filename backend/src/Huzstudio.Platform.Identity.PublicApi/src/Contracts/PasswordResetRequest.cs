namespace Huzstudio.Platform.Identity.PublicApi;

public sealed record PasswordResetRequest(string? Email)
{
    public override string ToString() => nameof(PasswordResetRequest);
}

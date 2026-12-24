namespace Huzstudio.Platform.Identity.PublicApi;

public sealed record ChangeEmailRequest(string? Email, string? Password)
{
    public override string ToString() => nameof(ChangeEmailRequest);
}

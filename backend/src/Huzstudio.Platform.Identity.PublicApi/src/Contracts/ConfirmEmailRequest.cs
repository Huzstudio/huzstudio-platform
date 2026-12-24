namespace Huzstudio.Platform.Identity.PublicApi;

public sealed record ConfirmEmailRequest(string? UserId, string? Token, string? Password)
{
    public override string ToString() => nameof(ConfirmEmailRequest);
}

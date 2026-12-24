namespace Huzstudio.Platform.Identity.PublicApi;

public sealed record CompletePasswordResetRequest(string? UserId, string? Token, string? Password)
{
    public override string ToString() => nameof(CompletePasswordResetRequest);
}

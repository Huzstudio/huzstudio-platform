namespace Huzstudio.Platform.Identity.PublicApi;

public sealed record ResendConfirmationRequest(string? Email)
{
    public override string ToString() => nameof(ResendConfirmationRequest);
}

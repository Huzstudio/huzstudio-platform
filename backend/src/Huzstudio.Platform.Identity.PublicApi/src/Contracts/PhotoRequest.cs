namespace Huzstudio.Platform.Identity.PublicApi;

public sealed record PhotoRequest(string? Base64)
{
    public override string ToString() => nameof(PhotoRequest);
}

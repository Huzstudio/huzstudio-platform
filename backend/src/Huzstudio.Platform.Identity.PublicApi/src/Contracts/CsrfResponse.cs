namespace Huzstudio.Platform.Identity.PublicApi;

public sealed record CsrfResponse(string? Token)
{
    public override string ToString() => nameof(CsrfResponse);
}

namespace Huzstudio.Platform.Identity.PublicApi;

public sealed record CompleteEmailChangeRequest(string? UserId, string? Token)
{
    public override string ToString() => nameof(CompleteEmailChangeRequest);
}

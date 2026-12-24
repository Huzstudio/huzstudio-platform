namespace Huzstudio.Platform.Identity.PublicApi;

public sealed record ManagedUserDetail(string Id, string? Email, bool EmailConfirmed, bool Disabled, ProfileRequest? Profile,
    bool LegacyLocationNeedsReview, string Version)
{
    public override string ToString() => nameof(ManagedUserDetail);
}

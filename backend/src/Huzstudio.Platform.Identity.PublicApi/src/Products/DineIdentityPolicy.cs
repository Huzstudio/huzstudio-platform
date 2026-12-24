using OpenIddict.Abstractions;

namespace Huzstudio.Platform.Identity.PublicApi;

internal static class DineIdentityPolicy
{
    internal const string ClientId = "huzstudio-dine";
    internal const string Audience = "huzstudio.dine.api";
    internal const string Scope = "huzstudio.dine";

    internal static string[] Resources(IEnumerable<string> scopes)
    {
        var selected = scopes.ToHashSet(StringComparer.Ordinal);
        var resources = new List<string>();
        if (selected.Contains("huzstudio.profile") || selected.Contains("huzstudio.account")) { resources.Add(PublicAuthPolicy.Audience); }
        if (selected.Contains(Scope)) { resources.Add(Audience); }
        return resources.ToArray();
    }

    internal static bool Eligible(PublicUser user, string? stamp) =>
        !string.IsNullOrEmpty(stamp) && user.EmailConfirmed && !user.Disabled && user.FrozenAt is null && user.DeletionRequestedAt is null && user.DeletionScheduledAt is null && user.SecurityStamp == stamp;
}

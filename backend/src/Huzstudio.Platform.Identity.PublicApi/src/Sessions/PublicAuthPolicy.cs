namespace Huzstudio.Platform.Identity.PublicApi;

internal static class PublicAuthPolicy
{
    internal const string CookieScheme = "Huzstudio.Public.Session";
    internal const string SessionClaim = "huzstudio_session";
    internal const string StampClaim = "huzstudio_stamp";
    internal const string Audience = "huzstudio.public.profile";
    internal static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(8);
    internal static readonly TimeSpan RefreshLifetime = TimeSpan.FromDays(7);
}

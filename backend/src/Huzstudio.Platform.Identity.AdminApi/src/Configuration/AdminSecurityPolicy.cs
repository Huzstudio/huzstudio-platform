namespace Huzstudio.Platform.Identity.AdminApi;

internal static class AdminSecurityPolicy
{
    internal const string Scheme = "Huzstudio.Admin.Session";
    internal const string ApplicationName = "Huzstudio.Identity.Admin";
    internal const string TokenProvider = "huzstudio-admin-challenge";
    internal const string SessionClaim = "huzstudio_admin_session";
    internal const string StampClaim = "huzstudio_admin_stamp";
    internal const string RootRole = "00000000-0000-0000-0000-000000000001";
    internal const string ViewerRole = "00000000-0000-0000-0000-000000000002";
    internal const string ManagerRole = "00000000-0000-0000-0000-000000000003";
    internal const int MinimumPasswordLength = 15;
    internal const int MaximumPasswordLength = 128;
    internal const int HashIterations = 210000;
    internal static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(1);
    internal static readonly TimeSpan IdleTimeout = TimeSpan.FromMinutes(15);
    internal static readonly TimeSpan InvitationLifetime = TimeSpan.FromHours(1);
    internal static readonly TimeSpan ResetLifetime = TimeSpan.FromMinutes(30);
}

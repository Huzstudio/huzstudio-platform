namespace Huzstudio.Platform.Identity.PublicApi;

internal static class RegistrationPolicy
{
    internal const string TokenProvider = "public-email-confirmation";
    internal const string ApplicationName = "Huzstudio.Identity.Public";
    internal const string TokenPurpose = "Huzstudio.Public.EmailConfirmation.v1";
    internal const string OutboxPurpose = "Huzstudio.Public.ConfirmationOutbox.v1";
    internal const int MinimumPasswordLength = 15;
    internal const int MaximumPasswordLength = 128;
    internal const int HashIterations = 210_000;
    internal static readonly TimeSpan TokenLifetime = TimeSpan.FromHours(1);
    internal static readonly TimeSpan ResendInterval = TimeSpan.FromSeconds(60);
}

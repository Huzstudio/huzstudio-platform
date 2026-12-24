namespace Huzstudio.Platform.Identity.PublicApi;

public sealed record ManagedUserSecurity(bool EmailConfirmed, bool Disabled, bool MfaEnabled, DateTimeOffset? LockedUntil, int ActiveSessions);

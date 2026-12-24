namespace Huzstudio.Platform.Api;

internal sealed record OrganizationCursor(string Actor, string LastId, DateTimeOffset ExpiresAt);

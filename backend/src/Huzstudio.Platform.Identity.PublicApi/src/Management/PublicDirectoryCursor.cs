namespace Huzstudio.Platform.Identity.PublicApi;

internal sealed record PublicDirectoryCursor(string Actor, string Search, string After, DateTimeOffset ExpiresAt);

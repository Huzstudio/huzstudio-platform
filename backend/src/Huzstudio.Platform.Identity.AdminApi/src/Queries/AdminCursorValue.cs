namespace Huzstudio.Platform.Identity.AdminApi;

internal sealed record AdminCursorValue(string Kind, string ActorId, DateTimeOffset Time, string Id, DateTimeOffset ExpiresAt);

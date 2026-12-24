namespace Huzstudio.Platform.Identity.AdminApi;

public sealed record AdminSessionSummary(Guid Id, DateTimeOffset CreatedAt, DateTimeOffset LastSeenAt, DateTimeOffset ExpiresAt);

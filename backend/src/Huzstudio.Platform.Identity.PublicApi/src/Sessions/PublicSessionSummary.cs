namespace Huzstudio.Platform.Identity.PublicApi;

public sealed record PublicSessionSummary(Guid Id, DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt);

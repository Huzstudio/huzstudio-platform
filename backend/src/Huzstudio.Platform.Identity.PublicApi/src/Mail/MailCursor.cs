namespace Huzstudio.Platform.Identity.PublicApi;

internal sealed record MailCursor(string Actor, string Filter, DateTimeOffset CreatedAt, Guid Id, DateTimeOffset ExpiresAt);

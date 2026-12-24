namespace Huzstudio.Platform.Api;

internal sealed record DineOrganizationCursor(string Subject, Guid After, int PageSize, DateTimeOffset ExpiresAt);

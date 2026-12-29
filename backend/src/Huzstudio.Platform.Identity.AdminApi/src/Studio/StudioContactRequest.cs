namespace Huzstudio.Platform.Identity.AdminApi;

internal sealed record StudioContactRequest(string? Email, string? Body, string? Language, int? Topic);

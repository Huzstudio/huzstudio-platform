namespace Huzstudio.Platform.Identity.AdminApi;

internal sealed record SiteVisitEvent(Guid Id, string? Site, string? IpAddress, string? Route, string? UserAgent, string? CountryCode = null);

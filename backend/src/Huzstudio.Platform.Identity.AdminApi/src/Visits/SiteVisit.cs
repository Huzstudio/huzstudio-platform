namespace Huzstudio.Platform.Identity.AdminApi;

public sealed class SiteVisit
{
    public Guid Id { get; set; }
    public string Site { get; set; } = "";
    public string IpAddress { get; set; } = "";
    public string? CountryCode { get; set; }
    public string Route { get; set; } = "/";
    public string Browser { get; set; } = "unknown";
    public string Device { get; set; } = "unknown";
    public DateTimeOffset CreatedAt { get; set; }
}

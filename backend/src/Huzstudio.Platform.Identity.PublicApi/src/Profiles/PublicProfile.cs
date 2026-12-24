namespace Huzstudio.Platform.Identity.PublicApi;

public sealed class PublicProfile
{
    public string UserId { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public DateOnly? BirthDate { get; set; }
    public long? CountryId { get; set; }
    public long? AdministrativeAreaId { get; set; }
    public long? AdministrativeDistrictId { get; set; }
    public string? LegacyCountryCode { get; set; }
    public string? LegacyCity { get; set; }
    public string? LegacyDistrict { get; set; }
    public string? PhoneNumber { get; set; }
    public string? PhotoKey { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
}

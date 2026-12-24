namespace Huzstudio.Platform.Identity.PublicApi;

public sealed record ProfileRequest(string? FirstName, string? LastName, DateOnly? BirthDate = null,
    long? CountryId = null, long? AdministrativeAreaId = null, long? AdministrativeDistrictId = null, string? PhoneNumber = null)
{
    public override string ToString() => nameof(ProfileRequest);
}

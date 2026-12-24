namespace Huzstudio.Platform.Identity.PublicApi;

public sealed record RegisterRequest(string? Email, string? Password, string? FirstName = null, string? LastName = null,
    DateOnly? BirthDate = null, long? CountryId = null, long? AdministrativeAreaId = null, long? AdministrativeDistrictId = null, string? PhoneNumber = null)
{
    public override string ToString() => nameof(RegisterRequest);
    public ProfileRequest Profile() => new(FirstName, LastName, BirthDate, CountryId, AdministrativeAreaId, AdministrativeDistrictId, PhoneNumber);
}

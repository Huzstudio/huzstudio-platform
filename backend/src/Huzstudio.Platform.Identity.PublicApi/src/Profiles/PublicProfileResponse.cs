namespace Huzstudio.Platform.Identity.PublicApi;

public sealed record PublicProfileResponse(string UserId, string? Email, bool EmailConfirmed, string FirstName, string LastName,
    DateOnly? BirthDate, long? CountryId, long? AdministrativeAreaId, long? AdministrativeDistrictId,
    bool LegacyLocationNeedsReview, string? PhoneNumber, bool PhoneNumberConfirmed, bool HasPhoto)
{
    public override string ToString() => nameof(PublicProfileResponse);
}

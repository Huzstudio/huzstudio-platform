using System.Text.RegularExpressions;

namespace Huzstudio.Platform.Identity.PublicApi;

internal static class ProfileInput
{
    internal static bool Valid(ProfileRequest? value) => value is not null && Text(value.FirstName, 100, true) && Text(value.LastName, 100, true)
        && (value.BirthDate is null || value.BirthDate >= new DateOnly(1900, 1, 1) && value.BirthDate <= DateOnly.FromDateTime(DateTime.UtcNow))
        && (value.CountryId is null || value.CountryId > 0)
        && (value.AdministrativeAreaId is null || value.AdministrativeAreaId > 0 && value.CountryId is not null)
        && (value.AdministrativeDistrictId is null || value.AdministrativeDistrictId > 0 && value.AdministrativeAreaId is not null)
        && (value.PhoneNumber is null || Regex.IsMatch(value.PhoneNumber, @"^\+[1-9][0-9]{7,14}$", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(50)));
    private static bool Text(string? value, int limit, bool required = false) => value is null ? !required :
        !string.IsNullOrWhiteSpace(value) && value.Length <= limit && !value.Any(char.IsControl);
    internal static void Apply(PublicProfile profile, ProfileRequest value)
    {
        profile.FirstName = value.FirstName!.Trim(); profile.LastName = value.LastName!.Trim();
        profile.BirthDate = value.BirthDate; profile.CountryId = value.CountryId;
        profile.AdministrativeAreaId = value.AdministrativeAreaId; profile.AdministrativeDistrictId = value.AdministrativeDistrictId;
        if (value.CountryId is not null)
        { profile.LegacyCountryCode = null; profile.LegacyCity = null; profile.LegacyDistrict = null; }
        profile.PhoneNumber = value.PhoneNumber;
        profile.Version = Guid.NewGuid();
    }
}

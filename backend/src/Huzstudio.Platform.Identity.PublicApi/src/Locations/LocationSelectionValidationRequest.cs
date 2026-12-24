namespace Huzstudio.Platform.Identity.PublicApi;

internal sealed record LocationSelectionValidationRequest(long? CountryId, long? AdministrativeAreaId, long? AdministrativeDistrictId)
{
    public override string ToString() => nameof(LocationSelectionValidationRequest);
}

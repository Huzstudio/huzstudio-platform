namespace Huzstudio.Platform.Api;

public sealed record LocationSelectionRequest(long? CountryId, long? AdministrativeAreaId, long? AdministrativeDistrictId)
{
    public override string ToString() => nameof(LocationSelectionRequest);
}

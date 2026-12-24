namespace Huzstudio.Platform.Api;

public sealed record LocationResponse(long Id, string Name, string AsciiName, string CountryCode, string ContinentCode,
    string Kind, int Level, long? ParentId, long[] Ancestors, double? Latitude, double? Longitude, DateOnly? SourceModified,
    bool ParentIncomplete, bool Disabled, bool SourcePresent, Guid Version)
{
    internal static LocationResponse From(LocationEntry row) => new(row.Id, row.Name, row.AsciiName, row.CountryCode, row.ContinentCode,
        row.Kind, row.Level, row.ParentId, row.Ancestors, row.Latitude, row.Longitude, row.SourceModified, row.ParentIncomplete, row.Disabled, row.SourcePresent, row.Version);
}

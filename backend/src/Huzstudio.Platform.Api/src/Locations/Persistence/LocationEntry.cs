namespace Huzstudio.Platform.Api;

public sealed class LocationEntry
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public string AsciiName { get; set; } = "";
    public string SearchName { get; set; } = "";
    public string CountryCode { get; set; } = "";
    public string ContinentCode { get; set; } = "";
    public string Kind { get; set; } = "";
    public int Level { get; set; }
    public long? ParentId { get; set; }
    public long[] Ancestors { get; set; } = [];
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public DateOnly? SourceModified { get; set; }
    public bool ParentIncomplete { get; set; }
    public bool Disabled { get; set; }
    public bool SourcePresent { get; set; } = true;
    public Guid SnapshotId { get; set; }
    public Guid Version { get; set; }
}

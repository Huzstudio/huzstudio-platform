namespace Huzstudio.Platform.Api;

public sealed class LocationDataset
{
    public int Id { get; set; } = 1;
    public string Sha256 { get; set; } = "";
    public DateTimeOffset ImportedAt { get; set; }
    public string Manifest { get; set; } = "";
    public long Count { get; set; }
    public Guid SnapshotId { get; set; }
}

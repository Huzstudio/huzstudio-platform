namespace Huzstudio.Platform.Api;

public sealed class PlatformProduct
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public bool Disabled { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
}

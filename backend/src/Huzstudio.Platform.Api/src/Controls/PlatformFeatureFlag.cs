namespace Huzstudio.Platform.Api;

/// <summary>Product feature switch; enabled globally, or only for listed organizations/products and a stable percentage bucket.</summary>
public sealed class PlatformFeatureFlag
{
    public string Key { get; set; } = "";
    public string Description { get; set; } = "";
    public bool Enabled { get; set; }
    public string Products { get; set; } = "[]";
    public string Organizations { get; set; } = "[]";
    public int Percentage { get; set; } = 100;
    public string UpdatedBy { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid Version { get; set; } = Guid.NewGuid();
}

namespace Huzstudio.Platform.Api;

public sealed class PlatformAnnouncement
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Product { get; set; } = "all";
    public string Severity { get; set; } = "info";
    public string Message { get; set; } = "";
    public DateTimeOffset StartsAt { get; set; }
    public DateTimeOffset EndsAt { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid Version { get; set; } = Guid.NewGuid();
}

namespace Huzstudio.Platform.Api;

public sealed class PlatformCommandReceipt
{
    public string Id { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

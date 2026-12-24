namespace Huzstudio.Platform.Identity.PublicApi;

public sealed class ManagementCommandReceipt
{
    public string Id { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

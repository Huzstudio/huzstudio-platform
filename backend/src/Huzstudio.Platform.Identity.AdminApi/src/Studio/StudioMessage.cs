namespace Huzstudio.Platform.Identity.AdminApi;

public sealed class StudioMessage
{
    public long Id { get; set; }
    public required string Email { get; set; }
    public required string Subject { get; set; }
    public required string Body { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

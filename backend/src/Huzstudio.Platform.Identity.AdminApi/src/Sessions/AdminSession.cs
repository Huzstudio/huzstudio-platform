namespace Huzstudio.Platform.Identity.AdminApi;

public sealed class AdminSession
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = "";
    public string SecurityStamp { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset LastSeenAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public DateTimeOffset? ElevatedUntil { get; set; }
}

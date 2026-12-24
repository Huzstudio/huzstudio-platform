namespace Huzstudio.Platform.Identity.PublicApi;

public sealed class MailMessage
{
    public Guid Id { get; set; }
    public Guid? BatchId { get; set; }
    public string? RequestHash { get; set; }
    public string UserId { get; set; } = "";
    public string Recipient { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Purpose { get; set; } = "manual";
    public string Category { get; set; } = "operational";
    public string Status { get; set; } = "queued";
    public string? ProtectedBody { get; set; }
    public string? ActorId { get; set; }
    public string? LastError { get; set; }
    public int Attempts { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset NextAttemptAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? AcceptedAt { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
}

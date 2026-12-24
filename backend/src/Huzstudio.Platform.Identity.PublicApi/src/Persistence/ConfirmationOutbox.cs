namespace Huzstudio.Platform.Identity.PublicApi;

public sealed class ConfirmationOutbox
{
    public string Purpose { get; set; } = "confirmation";
    public Guid Id { get; set; }
    public string UserId { get; set; } = "";
    public string TokenHash { get; set; } = "";
    public string ProtectedPayload { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? DeliveredAt { get; set; }
}

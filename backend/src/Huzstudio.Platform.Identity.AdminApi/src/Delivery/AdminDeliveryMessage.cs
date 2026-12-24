namespace Huzstudio.Platform.Identity.AdminApi;

public sealed record AdminDeliveryMessage(string Email, string UserId, string Token, string Purpose, DateTimeOffset ExpiresAt)
{
    public override string ToString() => nameof(AdminDeliveryMessage);
}

namespace Huzstudio.Platform.Identity.AdminApi;

internal interface IAdminMessageDelivery
{
    void RemoveExpired();
    Task DeliverAsync(Guid id, AdminDeliveryMessage message, CancellationToken token);
}

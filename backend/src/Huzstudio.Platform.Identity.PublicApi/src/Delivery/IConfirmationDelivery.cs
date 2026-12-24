namespace Huzstudio.Platform.Identity.PublicApi;

internal interface IConfirmationDelivery
{
    void RemoveExpired();
    Task DeliverAsync(Guid deliveryId, ConfirmationMessage message, CancellationToken cancellationToken);
}

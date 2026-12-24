using Huzstudio.Platform.Identity.Hosting;

namespace Huzstudio.Platform.Identity.PublicApi;

internal sealed class LocalFileConfirmationDelivery(LocalConfirmationOptions options, TimeProvider clock, PublicFrontendLinks links) : IConfirmationDelivery
{
    private readonly PrivateJsonMailbox mailbox = new(options.MailboxDirectory, clock);
    public void RemoveExpired() => mailbox.RemoveExpired();
    public Task DeliverAsync(Guid deliveryId, ConfirmationMessage message, CancellationToken cancellationToken) => mailbox.WriteAsync(deliveryId, message with { ActionUrl = links.For(message) }, message.ExpiresAt, cancellationToken);
}

using Huzstudio.Platform.Identity.Hosting;

namespace Huzstudio.Platform.Identity.AdminApi;

internal sealed class LocalAdminMessageDelivery(IdentitySecretPaths paths, TimeProvider clock) : IAdminMessageDelivery
{
    private readonly PrivateJsonMailbox mailbox = new(paths.MailboxDirectory, clock);
    public void RemoveExpired() => mailbox.RemoveExpired();
    public Task DeliverAsync(Guid id, AdminDeliveryMessage message, CancellationToken token) => mailbox.WriteAsync(id, message, message.ExpiresAt, token);
}

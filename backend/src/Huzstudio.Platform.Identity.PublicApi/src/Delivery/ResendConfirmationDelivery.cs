using Huzstudio.Platform.Identity.Hosting;

namespace Huzstudio.Platform.Identity.PublicApi;

internal sealed class ResendConfirmationDelivery(ResendEmailSender sender, PublicFrontendLinks links) : IConfirmationDelivery
{
    public void RemoveExpired() { }
    public Task DeliverAsync(Guid deliveryId, ConfirmationMessage message, CancellationToken cancellationToken)
    {
        var content = PublicAuthEmailCatalog.ForPurpose(message.Purpose);
        string? link = links.For(message);
        string? html = link is not null ? AuthEmailTemplate.Render(content, link) : null;
        string instructions = link is null
            ? "Kullanıcı: " + message.UserId + "\nDoğrulama kodu: " + message.Token
            : "İşlemi tamamlamak için bu bağlantıyı aç:\n" + link;
        return sender.SendAsync("huzstudio-identity", deliveryId, new(message.Email, "Huzstudio — " + content.Subject,
            content.Title + "\n\n" + content.Description + "\n\n" + instructions +
            "\nSon geçerlilik (UTC): " + message.ExpiresAt.ToString("O") + "\n\n" + content.Footer, html), cancellationToken);
    }
}

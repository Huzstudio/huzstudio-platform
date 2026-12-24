using Huzstudio.Platform.Identity.Hosting;

namespace Huzstudio.Platform.Identity.AdminApi;

internal sealed class ResendAdminMessageDelivery(ResendEmailSender sender) : IAdminMessageDelivery
{
    public void RemoveExpired() { }
    public Task DeliverAsync(Guid id, AdminDeliveryMessage message, CancellationToken token)
    {
        string action = message.Purpose == "invitation" ? "Yönetici daveti ve ilk parola kurulumu" : "Yönetici parola sıfırlama";
        return sender.SendAsync("huzstudio-admin", id, new(message.Email, "Huzstudio Yönetim — " + action,
            action + "\nYönetici: " + message.UserId + "\nKod: " + message.Token + "\nSon geçerlilik (UTC): " + message.ExpiresAt.ToString("O") +
            "\nBu işlem genel kullanıcı hesabına erişim sağlamaz. İşlemi sen başlatmadıysan iletiyi yok say."), token);
    }
}

using Huzstudio.Platform.Identity.Hosting;
namespace Huzstudio.Platform.Identity.PublicApi;

internal sealed class MailDelivery(IServiceProvider services, IConfiguration configuration, LocalConfirmationOptions local, TimeProvider clock)
{
    internal Task SendAsync(MailMessage message, string body, CancellationToken token)
    {
        var email = new IdentityEmail(message.Recipient, message.Subject, body);
        if (configuration["Delivery:Mode"] == "Resend")
        { return services.GetRequiredService<ResendEmailSender>().SendAsync("huzstudio-identity", message.Id, email, token); }
        return new PrivateJsonMailbox(local.MailboxDirectory, clock).WriteAsync(message.Id, email, message.ExpiresAt, token);
    }
}

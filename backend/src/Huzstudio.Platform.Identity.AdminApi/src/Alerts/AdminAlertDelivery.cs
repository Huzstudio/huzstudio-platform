using Huzstudio.Platform.Identity.Hosting;

namespace Huzstudio.Platform.Identity.AdminApi;

/// <summary>Operational alert email to administrators; Resend in production, private local mailbox in Development.</summary>
internal sealed class AdminAlertDelivery(IServiceProvider services, IConfiguration configuration, IdentitySecretPaths paths, TimeProvider clock)
{
    internal Task SendAsync(Guid id, string recipient, string subject, string text, CancellationToken token)
    {
        var email = new IdentityEmail(recipient, subject, text);
        if (configuration["AdminDelivery:Mode"] == "Resend") { return services.GetRequiredService<ResendEmailSender>().SendAsync("huzstudio-admin", id, email, token); }
        return new PrivateJsonMailbox(paths.MailboxDirectory, clock).WriteAsync(id, email, clock.GetUtcNow().AddDays(1), token);
    }
}

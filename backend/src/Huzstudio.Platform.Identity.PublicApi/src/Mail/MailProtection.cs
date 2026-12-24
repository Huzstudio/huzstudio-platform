using Microsoft.AspNetCore.DataProtection;
namespace Huzstudio.Platform.Identity.PublicApi;

internal sealed class MailProtection(IDataProtectionProvider provider)
{
    private readonly IDataProtector protector = provider.CreateProtector("Huzstudio.Public.Mail.Body.v1");
    internal string Protect(string body) => protector.Protect(body);
    internal string Unprotect(string body) => protector.Unprotect(body);
}

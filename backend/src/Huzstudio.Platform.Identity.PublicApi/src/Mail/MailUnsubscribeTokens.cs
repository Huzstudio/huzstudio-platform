using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace Huzstudio.Platform.Identity.PublicApi;

/// <summary>Opaque, user-bound unsubscribe tokens valid for one year; they only ever withdraw consent.</summary>
internal sealed class MailUnsubscribeTokens(IDataProtectionProvider provider)
{
    private readonly ITimeLimitedDataProtector protector = provider.CreateProtector("Huzstudio.Public.Mail.Unsubscribe.v1").ToTimeLimitedDataProtector();
    internal string Issue(string userId) => protector.Protect(userId, TimeSpan.FromDays(365));
    internal string? Read(string? token)
    {
        if (token is not { Length: > 0 and <= 1024 }) { return null; }
        try { string value = protector.Unprotect(token); return Guid.TryParse(value, out _) ? value : null; }
        catch (CryptographicException) { return null; }
    }
}

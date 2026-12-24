using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;

namespace Huzstudio.Platform.Identity.PublicApi;

internal sealed class ConfirmationProtection(IDataProtectionProvider provider)
{
    private readonly IDataProtector protector = provider.CreateProtector(RegistrationPolicy.OutboxPurpose);
    internal string Protect(ConfirmationMessage message) => protector.Protect(JsonSerializer.Serialize(message));
    internal ConfirmationMessage Unprotect(string payload) => JsonSerializer.Deserialize<ConfirmationMessage>(protector.Unprotect(payload))
        ?? throw new InvalidOperationException("Confirmation payload is invalid.");
}

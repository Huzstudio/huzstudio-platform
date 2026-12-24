using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;

namespace Huzstudio.Platform.Identity.AdminApi;

internal sealed class AdminMessageProtection(IDataProtectionProvider provider)
{
    private readonly IDataProtector protector = provider.CreateProtector("Huzstudio.Admin.Outbox.v1");
    internal string Protect(AdminDeliveryMessage message) => protector.Protect(JsonSerializer.Serialize(message));
    internal AdminDeliveryMessage Unprotect(string value) => JsonSerializer.Deserialize<AdminDeliveryMessage>(protector.Unprotect(value)) ?? throw new InvalidOperationException("Invalid admin delivery payload.");
}

using System.Text.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace Huzstudio.Platform.Identity.AdminApi;

internal sealed class AdminCursorCodec(IDataProtectionProvider protection, TimeProvider clock)
{
    private readonly IDataProtector protector = protection.CreateProtector("Huzstudio.Admin.Cursor.v1");
    internal string Encode(string kind, string actor, DateTimeOffset time, string id) => protector.Protect(JsonSerializer.Serialize(new AdminCursorValue(kind, actor, time, id, clock.GetUtcNow().AddMinutes(15))));
    internal bool TryDecode(string? input, string kind, string actor, out AdminCursorValue? value)
    {
        value = null; if (input is null) { return true; }
        if (input.Length > 4096) { return false; }
        try
        {
            value = JsonSerializer.Deserialize<AdminCursorValue>(protector.Unprotect(input));
            return value is not null && value.Kind == kind && value.ActorId == actor && value.ExpiresAt > clock.GetUtcNow() && Guid.TryParse(value.Id, out _);
        }
        catch (Exception error) when (error is CryptographicException or JsonException or FormatException) { return false; }
    }
}

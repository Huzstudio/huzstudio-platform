using System.Security.Cryptography;
using System.Text;

namespace Huzstudio.Platform.Api;

internal sealed class DineProductServiceKey
{
    private readonly byte[]? digest;
    internal DineProductServiceKey(string? key)
    {
        if (key is null) { return; }
        if (string.IsNullOrWhiteSpace(key) || key.Length is < 32 or > 256)
        { throw new InvalidOperationException("A separate Dine product service key of 32 to 256 characters is required."); }
        digest = SHA256.HashData(Encoding.UTF8.GetBytes(key));
    }
    internal bool Valid(HttpContext context)
    {
        var supplied = context.Request.Headers["X-Dine-Service-Key"];
        return digest is not null && supplied.Count == 1 && supplied[0] is { Length: >= 32 and <= 256 } key
            && CryptographicOperations.FixedTimeEquals(digest, SHA256.HashData(Encoding.UTF8.GetBytes(key)));
    }
}

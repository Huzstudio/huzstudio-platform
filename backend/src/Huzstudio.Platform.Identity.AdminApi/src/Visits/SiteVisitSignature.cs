using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Huzstudio.Platform.Identity.AdminApi;

internal static class SiteVisitSignature
{
    internal static bool Validate(string key, string time, string signature, byte[] body, DateTimeOffset now)
    {
        if (!long.TryParse(time, NumberStyles.None, CultureInfo.InvariantCulture, out long seconds)
            || seconds < now.ToUnixTimeSeconds() - 60 || seconds > now.ToUnixTimeSeconds() + 60 || signature.Length != 64) { return false; }
        try
        {
            byte[] bytes = Convert.FromBase64String(key);
            if (bytes.Length < 32) { return false; }
            byte[] expected = HMACSHA256.HashData(bytes, Encoding.UTF8.GetBytes("huzstudio-site-visit.v1\n" + time + "\n" + Convert.ToHexString(SHA256.HashData(body))));
            return CryptographicOperations.FixedTimeEquals(expected, Convert.FromHexString(signature));
        }
        catch (FormatException) { return false; }
    }
}

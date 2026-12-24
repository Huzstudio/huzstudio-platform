using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Huzstudio.Platform.Identity.PublicApi;

/// <summary>Verifies explicitly imported legacy hashes once, then upgrades them to Identity's current format.</summary>
public sealed class ImportedPublicPasswordHasher(IOptions<PasswordHasherOptions> options) : PasswordHasher<PublicUser>(options)
{
    public const string LegacyPrefix = "legacy-supabase-bcrypt-v1:";

    public override PasswordVerificationResult VerifyHashedPassword(PublicUser user, string hashedPassword, string providedPassword)
    {
        if (!hashedPassword.StartsWith(LegacyPrefix, StringComparison.Ordinal))
        {
            return base.VerifyHashedPassword(user, hashedPassword, providedPassword);
        }
        string hash = hashedPassword[LegacyPrefix.Length..];
        if (hash.Length != 60 || !(hash.StartsWith("$2a$", StringComparison.Ordinal) || hash.StartsWith("$2b$", StringComparison.Ordinal) || hash.StartsWith("$2y$", StringComparison.Ordinal))
            || !int.TryParse(hash.AsSpan(4, 2), out int cost) || cost is < 4 or > 14)
        {
            return PasswordVerificationResult.Failed;
        }
        try
        {
            return BCrypt.Net.BCrypt.Verify(providedPassword, hash) ? PasswordVerificationResult.SuccessRehashNeeded : PasswordVerificationResult.Failed;
        }
        catch (ArgumentException) { return PasswordVerificationResult.Failed; }
        catch (BCrypt.Net.SaltParseException) { return PasswordVerificationResult.Failed; }
    }
}

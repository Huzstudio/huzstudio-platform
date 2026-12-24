using Huzstudio.Platform.Identity.PublicApi;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
public sealed class ImportedPasswordTests
{
    [TestMethod]
    public void ImportedBcryptRequiresCurrentIdentityRehashOnlyAfterCorrectProof()
    {
        var user = new PublicUser();
        var hasher = new ImportedPublicPasswordHasher(Options.Create(new PasswordHasherOptions()));
        const string password = "Synthetic-import-password-only!";
        string legacy = ImportedPublicPasswordHasher.LegacyPrefix + BCrypt.Net.BCrypt.HashPassword(password, 4);
        Assert.AreEqual(PasswordVerificationResult.Failed, hasher.VerifyHashedPassword(user, legacy, "wrong"));
        Assert.AreEqual(PasswordVerificationResult.SuccessRehashNeeded, hasher.VerifyHashedPassword(user, legacy, password));
        string upgraded = hasher.HashPassword(user, password);
        Assert.IsFalse(upgraded.StartsWith(ImportedPublicPasswordHasher.LegacyPrefix, StringComparison.Ordinal));
        Assert.AreEqual(PasswordVerificationResult.Success, hasher.VerifyHashedPassword(user, upgraded, password));
        Assert.AreEqual(PasswordVerificationResult.Failed, hasher.VerifyHashedPassword(user, ImportedPublicPasswordHasher.LegacyPrefix + "invalid", password));
    }
}

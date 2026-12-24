using Huzstudio.Platform.Hosting;
using System.Security.Cryptography;
using Huzstudio.Platform.Identity.Hosting;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
public sealed class ManagementAssertionTests
{
    [TestMethod]
    public async Task ManagementAssertionRequiresIndependentSigningKeyAndCannotBeTampered()
    {
        var owner = new ManagementAssertion(Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
        var other = new ManagementAssertion(Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
        string actor = Guid.NewGuid().ToString(), token = owner.Issue(actor);
        Assert.AreEqual(actor, await owner.ValidateAsync(token)); Assert.IsNull(await other.ValidateAsync(token));
        Assert.IsNull(await owner.ValidateAsync(token + "tampered"));
        Assert.ThrowsExactly<InvalidOperationException>(() => new ManagementAssertion(Convert.ToBase64String(new byte[16])));
    }
    [TestMethod]
    public async Task ManagementAssertionBindsAudienceScopeMethodTargetAndBody()
    {
        string key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)); string actor = Guid.NewGuid().ToString();
        var assertion = new ManagementAssertion(key); string token = assertion.Issue(actor, "public-users.manage", "PUT", "/internal/admin/v1/users/one/status", "hash-one");
        Assert.AreEqual(actor, await assertion.ValidateAsync(token, "public-users.manage", "PUT", "/internal/admin/v1/users/one/status", "hash-one"));
        Assert.IsNull(await assertion.ValidateAsync(token));
        Assert.IsNull(await assertion.ValidateAsync(token, "public-users.manage", "PUT", "/internal/admin/v1/users/two/status", "hash-one"));
        Assert.IsNull(await assertion.ValidateAsync(token, "public-users.manage", "PUT", "/internal/admin/v1/users/one/status", "hash-two"));
        Assert.IsNull(await new ManagementAssertion(key, "huzstudio-platform-management").ValidateAsync(token, "public-users.manage", "PUT", "/internal/admin/v1/users/one/status", "hash-one"));
    }
}

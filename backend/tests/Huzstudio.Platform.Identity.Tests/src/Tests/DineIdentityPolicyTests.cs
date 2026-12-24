using Huzstudio.Platform.Identity.PublicApi;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
public sealed class DineIdentityPolicyTests
{
    [TestMethod]
    public void Resource_scopes_do_not_promote_account_or_unknown_tokens_into_Dine()
    {
        CollectionAssert.AreEqual(new[] { PublicAuthPolicy.Audience }, DineIdentityPolicy.Resources(["openid", "huzstudio.profile", "huzstudio.account"]));
        CollectionAssert.AreEqual(new[] { DineIdentityPolicy.Audience }, DineIdentityPolicy.Resources(["openid", DineIdentityPolicy.Scope]));
        Assert.AreEqual(0, DineIdentityPolicy.Resources(["openid", "unknown"]).Length);
    }
    [TestMethod]
    public void Mutable_account_flags_and_absent_stamps_fail_closed()
    {
        var user = new PublicUser { EmailConfirmed = true, SecurityStamp = "synthetic-stamp" };
        Assert.IsTrue(DineIdentityPolicy.Eligible(user, "synthetic-stamp"));
        Assert.IsFalse(DineIdentityPolicy.Eligible(user, null)); Assert.IsFalse(DineIdentityPolicy.Eligible(user, "stale"));
        user.Disabled = true; Assert.IsFalse(DineIdentityPolicy.Eligible(user, "synthetic-stamp")); user.Disabled = false;
        user.FrozenAt = DateTimeOffset.UtcNow; Assert.IsFalse(DineIdentityPolicy.Eligible(user, "synthetic-stamp")); user.FrozenAt = null;
        user.DeletionRequestedAt = DateTimeOffset.UtcNow; Assert.IsFalse(DineIdentityPolicy.Eligible(user, "synthetic-stamp")); user.DeletionRequestedAt = null;
        user.EmailConfirmed = false; Assert.IsFalse(DineIdentityPolicy.Eligible(user, "synthetic-stamp"));
    }
}

using Huzstudio.Platform.Identity.PublicApi;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
public sealed class DineClientProvisioningTests
{
    [TestMethod]
    [DataRow("https://dine.huzstudio.com/auth/callback", true)]
    [DataRow("https://dine-v2.huzstudio.com/auth/callback", true)]
    [DataRow("http://dine.huzstudio.com/auth/callback", false)]
    [DataRow("https://dine.huzstudio.com.attacker.example/auth/callback", false)]
    [DataRow("https://dine.huzstudio.com:8443/auth/callback", false)]
    [DataRow("https://user@dine.huzstudio.com/auth/callback", false)]
    [DataRow("https://dine.huzstudio.com/auth/callback?next=evil", false)]
    [DataRow("https://dine.huzstudio.com/auth/callback#evil", false)]
    [DataRow("https://dine.huzstudio.com/auth/callback/", false)]
    public void Callback_addition_accepts_only_exact_approved_https_targets(string value, bool expected)
    {
        Assert.AreEqual(expected, DineClientProvisioning.IsProductionCallback(value));
    }
}

using System.Security.Cryptography;
using System.Text;
using Huzstudio.Platform.Identity.AdminApi;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
public sealed class SiteVisitTests
{
    [TestMethod]
    public void SignaturesBindBodyAndTimeAndRejectStaleMalformedAndWrongKeys()
    {
        byte[] key = RandomNumberGenerator.GetBytes(32), body = Encoding.UTF8.GetBytes("synthetic");
        var now = DateTimeOffset.UtcNow; string time = now.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture);
        string signature = Convert.ToHexString(HMACSHA256.HashData(key, Encoding.UTF8.GetBytes("huzstudio-site-visit.v1\n" + time + "\n" + Convert.ToHexString(SHA256.HashData(body)))));
        Assert.IsTrue(SiteVisitSignature.Validate(Convert.ToBase64String(key), time, signature, body, now));
        Assert.IsFalse(SiteVisitSignature.Validate(Convert.ToBase64String(key), time, signature, Encoding.UTF8.GetBytes("tampered"), now));
        Assert.IsFalse(SiteVisitSignature.Validate(Convert.ToBase64String(key), time, signature, body, now.AddSeconds(61)));
        Assert.IsFalse(SiteVisitSignature.Validate(Convert.ToBase64String(key), time, signature, body, now.AddSeconds(-61)));
        Assert.IsFalse(SiteVisitSignature.Validate(Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)), time, signature, body, now));
        Assert.IsFalse(SiteVisitSignature.Validate("invalid", time, signature, body, now));
        Assert.IsFalse(SiteVisitSignature.Validate(Convert.ToBase64String(key), time, new string('z', 64), body, now));
        Assert.IsFalse(SiteVisitSignature.Validate(Convert.ToBase64String(key), long.MinValue.ToString(System.Globalization.CultureInfo.InvariantCulture), signature, body, now));
    }
    [TestMethod]
    public void VisitValidationExcludesOtherHostsQueriesIdsAndUnboundedUserAgent()
    {
        var input = new SiteVisitEvent(Guid.NewGuid(), "auth", "::ffff:192.0.2.1", "/signin", "Mozilla/5.0 (Windows NT 10.0) Chrome/100");
        var row = SiteVisitEndpoints.Parse(input, DateTimeOffset.UtcNow);
        Assert.IsNotNull(row); Assert.IsNull(row.CountryCode); Assert.AreEqual("192.0.2.1", row.IpAddress); Assert.AreEqual("Chrome", row.Browser); Assert.AreEqual("desktop", row.Device);
        Assert.IsNull(SiteVisitEndpoints.Parse(input with { Site = "customer-dine" }, DateTimeOffset.UtcNow));
        Assert.IsNull(SiteVisitEndpoints.Parse(input with { IpAddress = "192.0.2.1, 1.2.3.4" }, DateTimeOffset.UtcNow));
        Assert.IsNull(SiteVisitEndpoints.Parse(input with { Route = "/signin?token=secret" }, DateTimeOffset.UtcNow));
        Assert.IsNull(SiteVisitEndpoints.Parse(input with { Route = "/users/12345" }, DateTimeOffset.UtcNow));
        Assert.IsNull(SiteVisitEndpoints.Parse(input with { UserAgent = new string('x', 513) }, DateTimeOffset.UtcNow));
        Assert.IsFalse(AdminPermissions.ReadOnly.Contains(AdminPermissions.SiteVisitsRead));
        Assert.IsFalse(AdminPermissions.AccessManagement.Contains(AdminPermissions.SiteVisitsRead));
    }
    [TestMethod]
    public void CountryHintIsOptionalNormalizedAndNeverUsesInvalidValues()
    {
        var input = new SiteVisitEvent(Guid.NewGuid(), "auth", "192.0.2.1", "/signin", "Synthetic", "tr");
        Assert.AreEqual("TR", SiteVisitEndpoints.Parse(input, DateTimeOffset.UtcNow)!.CountryCode);
        foreach (string? country in new string?[] { null, "", "XX", "ZZ", "T1", "TR,US", "Türkiye", "\nTR" })
        {
            Assert.IsNull(SiteVisitEndpoints.Parse(input with { CountryCode = country }, DateTimeOffset.UtcNow)!.CountryCode);
        }
    }

}

using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Huzstudio.Platform.Identity.AdminApi;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
[TestCategory("PostgreSQL")]
public sealed class SiteVisitAccessTests
{
    [TestMethod]
    public async Task SignedVisitsAreIdempotentFilteredPermissionProtectedAndAudited()
    {
        using var root = new AdminAuthFixture(true); await root.LoginAsync();
        using var anonymous = new AdminAuthFixture();
        using var denied = await anonymous.Client.GetAsync("/admin/v1/site-visits"); Assert.AreEqual(HttpStatusCode.Unauthorized, denied.StatusCode);
        using var reader = new AdminAuthFixture();
        string role = await root.RoleAsync("platform.users.read"); await root.InviteAsync(reader, role); await reader.AcceptAsync(); await reader.LoginAsync();
        using var forbidden = await reader.Client.GetAsync("/admin/v1/site-visits"); Assert.AreEqual(HttpStatusCode.Forbidden, forbidden.StatusCode);
        byte[] key = Convert.FromBase64String(Environment.GetEnvironmentVariable("SITE_VISITS_TEST_KEY")!);
        var id = Guid.NewGuid(); string body = JsonSerializer.Serialize(new { id, site = "auth", ipAddress = "192.0.2.42", route = "/signin", userAgent = "Synthetic Bot", countryCode = "TR" });
        string time = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture);
        string signature = Convert.ToHexString(HMACSHA256.HashData(key, Encoding.UTF8.GetBytes("huzstudio-site-visit.v1\n" + time + "\n" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(body))))));
        for (int attempt = 0; attempt < 2; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/admin/v1/site-visits/ingest") { Content = new StringContent(body, Encoding.UTF8, "application/json") };
            request.Headers.Add("X-Visit-Time", time); request.Headers.Add("X-Visit-Signature", signature);
            using var response = await anonymous.Client.SendAsync(request); Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);
        }
        using var unsigned = await anonymous.Client.PostAsync("/admin/v1/site-visits/ingest", new StringContent(body, Encoding.UTF8, "application/json")); Assert.AreEqual(HttpStatusCode.Unauthorized, unsigned.StatusCode);
        using var result = await root.Client.GetAsync("/admin/v1/site-visits?site=auth&ip=192.0.2.42"); result.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await result.Content.ReadAsStringAsync());
        Assert.AreEqual(1, json.RootElement.GetProperty("items").EnumerateArray().Count(row => row.GetProperty("id").GetGuid() == id));
        Assert.AreEqual("TR", json.RootElement.GetProperty("items").EnumerateArray().Single(row => row.GetProperty("id").GetGuid() == id).GetProperty("countryCode").GetString());
        Assert.IsTrue(result.Headers.CacheControl!.NoStore);
        using var invalid = await root.Client.GetAsync("/admin/v1/site-visits?site=customer"); Assert.AreEqual(HttpStatusCode.BadRequest, invalid.StatusCode);
        using var audit = await root.Client.GetAsync("/admin/v1/audit-events?event=site_visits_read"); audit.EnsureSuccessStatusCode();
        using var events = JsonDocument.Parse(await audit.Content.ReadAsStringAsync()); Assert.IsTrue(events.RootElement.GetProperty("items").GetArrayLength() > 0);
    }
    [TestMethod]
    public async Task RecentVisitsPaginateWithoutExpiredRowsAndRejectChangedFilterCursors()
    {
        using var root = new AdminAuthFixture(true); await root.LoginAsync();
        await using var store = new IdentityStoreFixture<AdminUser, AdminIdentityDbContext>("ADMIN_RUNTIME");
        var database = store.Services.GetRequiredService<AdminIdentityDbContext>();
        var now = DateTimeOffset.UtcNow;
        for (int index = 0; index < 28; index++)
        {
            database.SiteVisits.Add(new SiteVisit { Id = Guid.NewGuid(), Site = "account", IpAddress = "2001:db8::42", Route = "/profile", CreatedAt = index == 27 ? now.AddDays(-31) : now.AddSeconds(-index) });
        }
        await database.SaveChangesAsync();
        const string path = "/admin/v1/site-visits?site=account&ip=2001:db8::42";
        using var first = await root.Client.GetAsync(path); first.EnsureSuccessStatusCode();
        using var page = JsonDocument.Parse(await first.Content.ReadAsStringAsync());
        Assert.AreEqual(25, page.RootElement.GetProperty("items").GetArrayLength());
        string cursor = page.RootElement.GetProperty("nextCursor").GetString()!;
        using var second = await root.Client.GetAsync(path + "&cursor=" + Uri.EscapeDataString(cursor)); second.EnsureSuccessStatusCode();
        using var tail = JsonDocument.Parse(await second.Content.ReadAsStringAsync());
        Assert.AreEqual(2, tail.RootElement.GetProperty("items").GetArrayLength());
        Assert.AreEqual(JsonValueKind.Null, tail.RootElement.GetProperty("nextCursor").ValueKind);
        using var changed = await root.Client.GetAsync("/admin/v1/site-visits?site=auth&ip=2001:db8::42&cursor=" + Uri.EscapeDataString(cursor));
        Assert.AreEqual(HttpStatusCode.BadRequest, changed.StatusCode);
    }

}

using System.Net;
using System.Text.Json;
using Huzstudio.Platform.Identity.AdminApi;
using Microsoft.VisualStudio.TestTools.UnitTesting;
namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
[TestCategory("PostgreSQL")]
public sealed class MenuVisitAccessTests
{
    [TestMethod]
    public async Task Visit_details_require_separate_permission_and_reads_are_audited()
    {
        using var root = new AdminAuthFixture(true); await root.LoginAsync();
        using var reader = new AdminAuthFixture();
        string businessRole = await root.RoleAsync("products.dine.read");
        await root.InviteAsync(reader, businessRole); await reader.AcceptAsync(); await reader.LoginAsync();
        using var anonymous = new AdminAuthFixture();
        foreach (string path in new[] { "/admin/v1/dine/visits", "/admin/v1/dine/visit-totals" })
        {
            using var unsigned = await anonymous.Client.GetAsync(path); Assert.AreEqual(HttpStatusCode.Unauthorized, unsigned.StatusCode);
            using var forbidden = await reader.Client.GetAsync(path); Assert.AreEqual(HttpStatusCode.Forbidden, forbidden.StatusCode);
        }
        using var permitted = new AdminAuthFixture(); string role = await root.RoleAsync("products.dine.visits.read");
        await root.InviteAsync(permitted, role); await permitted.AcceptAsync(); await permitted.LoginAsync();
        using var result = await permitted.Client.GetAsync("/admin/v1/dine/visits");
        Assert.AreEqual(Environment.GetEnvironmentVariable("DINE_ADMIN_TEST_ID") is null ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK, result.StatusCode);
        bool found = false; string? cursor = null;
        for (int page = 0; page < 100 && !found; page++)
        {
            using var audit = await root.Client.GetAsync("/admin/v1/audit-events?pageSize=100" + (cursor is null ? "" : "&cursor=" + Uri.EscapeDataString(cursor))); audit.EnsureSuccessStatusCode();
            using var json = JsonDocument.Parse(await audit.Content.ReadAsStringAsync());
            found = json.RootElement.GetProperty("items").EnumerateArray().Any(x => x.GetProperty("event").GetString() == "dine_visits_read" && x.GetProperty("actorId").GetString() == permitted.UserId);
            cursor = json.RootElement.GetProperty("nextCursor").GetString();
            if (cursor is null) { break; }
        }
        Assert.IsTrue(found);
    }
}

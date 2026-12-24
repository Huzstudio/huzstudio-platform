using System.Net;
using System.Text.Json;
using Huzstudio.Platform.Identity.AdminApi;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
[TestCategory("PostgreSQL")]
public sealed class DineManagementIntegrationTests
{
    [TestMethod]
    public async Task Dine_reads_require_an_explicit_permission_and_are_audited()
    {
        using var root = new AdminAuthFixture(true); await root.LoginAsync();
        using var viewer = new AdminAuthFixture(); await root.InviteAsync(viewer, AdminSecurityPolicy.ViewerRole); await viewer.AcceptAsync(); await viewer.LoginAsync();
        using var anonymous = new AdminAuthFixture();
        foreach (string path in new[] { "/admin/v1/dine/businesses", "/admin/v1/dine/issues", "/admin/v1/dine/businesses/" + Guid.NewGuid() })
        {
            using var unauthenticated = await anonymous.Client.GetAsync(path); Assert.AreEqual(HttpStatusCode.Unauthorized, unauthenticated.StatusCode);
            using var forbidden = await viewer.Client.GetAsync(path); Assert.AreEqual(HttpStatusCode.Forbidden, forbidden.StatusCode);
        }
        using var permitted = new AdminAuthFixture();
        string role = await root.RoleAsync("products.dine.read"); await root.InviteAsync(permitted, role); await permitted.AcceptAsync(); await permitted.LoginAsync();
        using var result = await permitted.Client.GetAsync("/admin/v1/dine/businesses");
        Assert.AreEqual(Environment.GetEnvironmentVariable("DINE_ADMIN_TEST_ID") is null ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK, result.StatusCode);
        using var audit = await root.Client.GetAsync("/admin/v1/audit-events?pageSize=100"); audit.EnsureSuccessStatusCode();
        using var events = JsonDocument.Parse(await audit.Content.ReadAsStringAsync());
        Assert.IsTrue(events.RootElement.GetProperty("items").EnumerateArray().Any(x => x.GetProperty("event").GetString() == "dine_management_read"));
        using var write = await permitted.Client.PostAsync("/admin/v1/dine/businesses", null); Assert.AreEqual(HttpStatusCode.MethodNotAllowed, write.StatusCode);
    }
}

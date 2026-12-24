using System.Net;
using Huzstudio.Platform.Identity.AdminApi;
using Microsoft.VisualStudio.TestTools.UnitTesting;
namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
[TestCategory("PostgreSQL")]
public sealed class DineBillingIntegrationTests
{
    [TestMethod]
    public async Task Billing_requires_distinct_read_manage_and_refund_permissions()
    {
        using var root = new AdminAuthFixture(true); await root.LoginAsync();
        using var viewer = new AdminAuthFixture(); await root.InviteAsync(viewer, AdminSecurityPolicy.ViewerRole); await viewer.AcceptAsync(); await viewer.LoginAsync();
        using var anonymous = new AdminAuthFixture();
        foreach (string route in new[] { "subscriptions", "orders", "settings", "catalog", "discounts", "catalog/products", "catalog/commands" })
        {
            using var denied = await viewer.Client.GetAsync("/admin/v1/dine/billing/" + route); Assert.AreEqual(HttpStatusCode.Forbidden, denied.StatusCode);
            using var unauthenticated = await anonymous.Client.GetAsync("/admin/v1/dine/billing/" + route); Assert.AreEqual(HttpStatusCode.Unauthorized, unauthenticated.StatusCode);
        }
        using var reader = new AdminAuthFixture(); string readRole = await root.RoleAsync("products.dine.billing.read"); await root.InviteAsync(reader, readRole); await reader.AcceptAsync(); await reader.LoginAsync();
        string business = Environment.GetEnvironmentVariable("DINE_ADMIN_TEST_ID") ?? Guid.NewGuid().ToString();
        using var preview = await reader.Client.GetAsync("/admin/v1/dine/billing/businesses/" + business + "/preview?action=refund"); Assert.AreEqual(HttpStatusCode.Forbidden, preview.StatusCode);
        using var noCsrf = new HttpRequestMessage(HttpMethod.Post, "/admin/v1/dine/billing/businesses/" + business + "/commands");
        reader.Client.DefaultRequestHeaders.Remove("X-CSRF-Token");
        using var csrfDenied = await reader.Client.SendAsync(noCsrf); Assert.AreEqual(HttpStatusCode.BadRequest, csrfDenied.StatusCode);
        await reader.CsrfAsync();
        using var command = await reader.WriteAsync(HttpMethod.Post, "/admin/v1/dine/billing/businesses/" + business + "/commands", new { action = "refund", token = "invalid", reason = "synthetic reason", commandId = Guid.NewGuid() }, null); Assert.AreEqual(HttpStatusCode.Forbidden, command.StatusCode);
        using var manager = new AdminAuthFixture(); string manageRole = await root.RoleAsync("products.dine.billing.read", "products.dine.billing.manage"); await root.InviteAsync(manager, manageRole); await manager.AcceptAsync(); await manager.LoginAsync();
        foreach (var client in new[] { reader, manager })
        {
            using var catalogDenied = await client.WriteAsync(HttpMethod.Post, "/admin/v1/dine/billing/catalog/preview", new { action = "discount-create", name = "Test" }, null);
            Assert.AreEqual(HttpStatusCode.Forbidden, catalogDenied.StatusCode);
            using var writeDenied = await client.WriteAsync(HttpMethod.Post, "/admin/v1/dine/billing/catalog/commands", new { action = "discount-create", token = "invalid", reason = "Test reason", commandId = Guid.NewGuid() }, null);
            Assert.AreEqual(HttpStatusCode.Forbidden, writeDenied.StatusCode);
        }
        using var refundDenied = await manager.Client.GetAsync("/admin/v1/dine/billing/businesses/" + business + "/preview?action=refund"); Assert.AreEqual(HttpStatusCode.Forbidden, refundDenied.StatusCode);
    }
}

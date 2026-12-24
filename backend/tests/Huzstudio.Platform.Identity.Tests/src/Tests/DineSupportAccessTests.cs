using System.Net;
using System.Net.Http.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;
namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
[TestCategory("PostgreSQL")]
public sealed class DineSupportAccessTests
{
    [TestMethod]
    public async Task Support_requires_explicit_read_write_and_csrf_grants()
    {
        using var root = new AdminAuthFixture(true); await root.LoginAsync();
        using var viewer = new AdminAuthFixture();
        string readRole = await root.RoleAsync("products.dine.support.read");
        await root.InviteAsync(viewer, readRole); await viewer.AcceptAsync(); await viewer.LoginAsync();
        string path = "/admin/v1/dine/support/" + Guid.NewGuid();
        using var anonymous = new AdminAuthFixture();
        using var denied = await anonymous.Client.GetAsync(path + "/workspace");
        Assert.AreEqual(HttpStatusCode.Unauthorized, denied.StatusCode);
        using var read = await viewer.Client.GetAsync(path + "/workspace");
        Assert.IsTrue(read.StatusCode is HttpStatusCode.ServiceUnavailable or HttpStatusCode.NotFound, "Support read status: " + (int)read.StatusCode);
        var command = new { commandId = Guid.NewGuid().ToString(), reason = "Synthetic support test", data = new { } };
        foreach (string suffix in new[] { "/menus", "/menus/" + Guid.NewGuid() + "/publication", "/domains/verify", "/assets", "/backups/" + Guid.NewGuid() + "/restore" })
        {
            using var forbidden = await viewer.Client.PostAsJsonAsync(path + suffix, command);
            Assert.AreEqual(HttpStatusCode.Forbidden, forbidden.StatusCode);
        }
        using var noCsrf = new HttpRequestMessage(HttpMethod.Put, path + "/workspace") { Content = JsonContent.Create(command) };
        // An empty header overrides the fixture's valid default header.
        noCsrf.Headers.Add("X-CSRF-Token", "");
        using var csrf = await root.Client.SendAsync(noCsrf);
        Assert.AreEqual(HttpStatusCode.BadRequest, csrf.StatusCode);
        using var unknown = await root.Client.PostAsJsonAsync(path + "/arbitrary-proxy", command);
        Assert.AreEqual(HttpStatusCode.NotFound, unknown.StatusCode);
        using var oversized = await root.Client.PostAsync("/admin-auth/v1/sessions", new StringContent(new string('x', 17000)));
        Assert.AreEqual(HttpStatusCode.RequestEntityTooLarge, oversized.StatusCode);
    }
}

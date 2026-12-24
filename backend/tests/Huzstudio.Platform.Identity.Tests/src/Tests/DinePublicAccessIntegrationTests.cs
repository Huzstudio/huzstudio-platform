using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
[TestCategory("PostgreSQL")]
public sealed class DinePublicAccessIntegrationTests
{
    [TestMethod]
    public async Task Public_eligibility_requires_current_enabled_organization_catalog_and_grant_without_a_user_subject()
    {
        using var user = new PublicAuthFixture(); await user.RegisterAsync(); string subject = (await user.Registration.UserAsync()).Id;
        using var platform = new HttpClient { BaseAddress = new Uri(Environment.GetEnvironmentVariable("PLATFORM_BASE_URL")!), Timeout = TimeSpan.FromSeconds(10) };
        using var anonymous = await platform.PostAsJsonAsync("/internal/products/v1/dine/public-access", new { organizationId = Guid.NewGuid() });
        Assert.AreEqual(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        platform.DefaultRequestHeaders.Add("X-Dine-Service-Key", Environment.GetEnvironmentVariable("DINE_SERVICE_KEY"));
        using var created = await platform.PostAsJsonAsync("/internal/products/v1/dine/organizations", new { subject, name = "Synthetic public eligibility", requestId = Guid.NewGuid() });
        Assert.AreEqual(HttpStatusCode.Created, created.StatusCode); string organization = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("organizationId").GetString()!;
        Assert.IsTrue(await Enabled(platform, organization)); Assert.IsFalse(await Enabled(platform, Guid.NewGuid().ToString()));
        using var root = new AdminAuthFixture(true); await root.LoginAsync(); string path = "/admin/v1/organizations/" + organization;
        using var revoked = await root.WriteAsync(HttpMethod.Delete, path + "/products/dine", null, await root.ETagAsync(path)); Assert.AreEqual(HttpStatusCode.NoContent, revoked.StatusCode);
        Assert.IsFalse(await Enabled(platform, organization));
        using var restored = await root.WriteAsync(HttpMethod.Put, path + "/products/dine", null, await root.ETagAsync(path)); Assert.AreEqual(HttpStatusCode.NoContent, restored.StatusCode);
        Assert.IsTrue(await Enabled(platform, organization));
        using var disabled = await root.WriteAsync(HttpMethod.Put, path, new { name = "Synthetic public eligibility", disabled = true }, await root.ETagAsync(path)); Assert.AreEqual(HttpStatusCode.NoContent, disabled.StatusCode);
        Assert.IsFalse(await Enabled(platform, organization));
        using var enabled = await root.WriteAsync(HttpMethod.Put, path, new { name = "Synthetic public eligibility", disabled = false }, await root.ETagAsync(path)); Assert.AreEqual(HttpStatusCode.NoContent, enabled.StatusCode);
        string product = "/admin/v1/products/dine";
        try
        {
            using var catalog = await root.WriteAsync(HttpMethod.Put, product, new { name = "Dine", disabled = true }, await root.ETagAsync(product)); Assert.AreEqual(HttpStatusCode.NoContent, catalog.StatusCode);
            Assert.IsFalse(await Enabled(platform, organization));
        }
        finally
        {
            using var restore = await root.WriteAsync(HttpMethod.Put, product, new { name = "Dine", disabled = false }, await root.ETagAsync(product)); Assert.AreEqual(HttpStatusCode.NoContent, restore.StatusCode);
        }
        Assert.IsTrue(await Enabled(platform, organization));
    }
    private static async Task<bool> Enabled(HttpClient client, string organization)
    {
        using var response = await client.PostAsJsonAsync("/internal/products/v1/dine/public-access", new { organizationId = organization }); Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var value = await response.Content.ReadFromJsonAsync<JsonElement>(); Assert.AreEqual(organization, value.GetProperty("organizationId").GetString());
        Assert.AreEqual(2, value.EnumerateObject().Count()); return value.GetProperty("enabled").GetBoolean();
    }
}

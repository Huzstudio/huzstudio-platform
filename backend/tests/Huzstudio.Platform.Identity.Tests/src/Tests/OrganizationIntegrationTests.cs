using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
[TestCategory("PostgreSQL")]
public sealed class OrganizationIntegrationTests
{
    [TestMethod]
    public async Task OrganizationMembershipPreservesLastOwnerAndProductAccess()
    {
        using var user = new PublicAuthFixture(); await user.RegisterAsync(); var owner = await user.Registration.UserAsync();
        using var member = new PublicAuthFixture(); await member.RegisterAsync(); var memberIdentity = await member.Registration.UserAsync();
        using var root = new AdminAuthFixture(true); await root.LoginAsync();
        using var created = await root.Client.PostAsJsonAsync("/admin/v1/organizations", new { name = "Synthetic organization", ownerUserId = owner.Id });
        Assert.AreEqual(HttpStatusCode.Created, created.StatusCode); var body = await created.Content.ReadFromJsonAsync<JsonElement>(); string path = "/admin/v1/organizations/" + body.GetProperty("id").GetString();
        using var lastOwner = await root.WriteAsync(HttpMethod.Delete, path + "/members/" + owner.Id, null, await root.ETagAsync(path)); Assert.AreEqual(HttpStatusCode.Conflict, lastOwner.StatusCode);
        using var promote = await root.WriteAsync(HttpMethod.Put, path + "/members/" + memberIdentity.Id, new { role = "Owner" }, await root.ETagAsync(path)); Assert.AreEqual(HttpStatusCode.NoContent, promote.StatusCode);
        using var demote = await root.WriteAsync(HttpMethod.Put, path + "/members/" + owner.Id, new { role = "Member" }, await root.ETagAsync(path)); Assert.AreEqual(HttpStatusCode.NoContent, demote.StatusCode);
        using var invalid = await root.WriteAsync(HttpMethod.Put, path + "/members/" + owner.Id, new { role = "SuperAdmin" }, await root.ETagAsync(path)); Assert.AreEqual(HttpStatusCode.BadRequest, invalid.StatusCode);
        using var phantom = await root.WriteAsync(HttpMethod.Put, path + "/members/" + Guid.NewGuid(), new { role = "Member" }, await root.ETagAsync(path)); Assert.AreEqual(HttpStatusCode.Conflict, phantom.StatusCode);
        string product = "synthetic-" + Guid.NewGuid().ToString("N");
        using var productCreated = await root.Client.PostAsJsonAsync("/admin/v1/products", new { id = product, name = "Synthetic product", disabled = false }); Assert.AreEqual(HttpStatusCode.Created, productCreated.StatusCode);
        string stale = await root.ETagAsync(path);
        using var granted = await root.WriteAsync(HttpMethod.Put, path + "/products/" + product, null, stale); Assert.AreEqual(HttpStatusCode.NoContent, granted.StatusCode);
        using var outdated = await root.WriteAsync(HttpMethod.Put, path, new { name = "stale", disabled = true }, stale); Assert.AreEqual(HttpStatusCode.PreconditionFailed, outdated.StatusCode);
        using var detail = await root.Client.GetAsync(path); var organization = await detail.Content.ReadFromJsonAsync<JsonElement>(); Assert.AreEqual(product, organization.GetProperty("products")[0].GetString());
        using var productDisabled = await root.WriteAsync(HttpMethod.Put, "/admin/v1/products/" + product, new { name = "Disabled synthetic product", disabled = true }, await root.ETagAsync("/admin/v1/products/" + product)); Assert.AreEqual(HttpStatusCode.NoContent, productDisabled.StatusCode);
        using var unavailableProduct = await root.WriteAsync(HttpMethod.Put, path + "/products/" + product, null, await root.ETagAsync(path)); Assert.AreEqual(HttpStatusCode.Conflict, unavailableProduct.StatusCode);
        using var removed = await root.WriteAsync(HttpMethod.Delete, path + "/products/" + product, null, await root.ETagAsync(path)); Assert.AreEqual(HttpStatusCode.NoContent, removed.StatusCode);
        using var disabled = await root.WriteAsync(HttpMethod.Put, path, new { name = "Disabled organization", disabled = true }, await root.ETagAsync(path)); Assert.AreEqual(HttpStatusCode.NoContent, disabled.StatusCode);
    }
    [TestMethod]
    public async Task PlatformApiRejectsPublicTokensAndUnprivilegedAdministrators()
    {
        using var user = new PublicAuthFixture(); await user.RegisterAsync(); await user.LoginAsync();
        using var direct = new HttpClient { BaseAddress = new Uri(Environment.GetEnvironmentVariable("PLATFORM_BASE_URL")!) };
        using var rejected = await direct.GetAsync("/internal/admin/v1/platform/organizations"); Assert.AreEqual(HttpStatusCode.Unauthorized, rejected.StatusCode);
        var tokens = await user.TokensAsync(); direct.DefaultRequestHeaders.Authorization = new("Bearer", tokens.GetProperty("access_token").GetString());
        using var token = await direct.GetAsync("/internal/admin/v1/platform/organizations"); Assert.AreEqual(HttpStatusCode.Unauthorized, token.StatusCode);
        using var root = new AdminAuthFixture(true); await root.LoginAsync(); using var viewer = new AdminAuthFixture(); await root.InviteAsync(viewer, "00000000-0000-0000-0000-000000000002"); await viewer.AcceptAsync(); await viewer.LoginAsync();
        using var noPermission = await viewer.Client.GetAsync("/admin/v1/organizations"); Assert.AreEqual(HttpStatusCode.Forbidden, noPermission.StatusCode);
        using var first = await root.Client.GetAsync("/admin/v1/organizations?pageSize=1"); Assert.AreEqual(HttpStatusCode.OK, first.StatusCode);
    }
}

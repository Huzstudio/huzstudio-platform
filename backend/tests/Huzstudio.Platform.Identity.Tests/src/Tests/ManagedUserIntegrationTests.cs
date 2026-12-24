using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Huzstudio.Platform.Identity.PublicApi;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
[TestCategory("PostgreSQL")]
public sealed class ManagedUserIntegrationTests
{
    [TestMethod]
    public async Task AdministrationProfileVersionAndAccountStatusPreserveCredentialBoundary()
    {
        await ProfileLocationTestData.SeedAsync();
        using var user = new PublicAuthFixture(); await user.RegisterAsync(); await user.LoginAsync();
        var identity = await user.Registration.UserAsync();
        using var root = new AdminAuthFixture(true); await root.LoginAsync();
        string path = "/admin/v1/users/" + identity.Id; string version = await root.ETagAsync(path);
        using var updated = await root.WriteAsync(HttpMethod.Put, path + "/profile", new ProfileRequest("Managed", "Profile"), version);
        Assert.AreEqual(HttpStatusCode.NoContent, updated.StatusCode);
        string profileVersion = await root.ETagAsync(path);
        using var invalidLocation = await root.WriteAsync(HttpMethod.Put, path + "/profile", new ProfileRequest("Managed", "Profile",
            CountryId: ProfileLocationTestData.CountryId, AdministrativeAreaId: ProfileLocationTestData.OtherAdministrativeAreaId), profileVersion);
        Assert.AreEqual(HttpStatusCode.BadRequest, invalidLocation.StatusCode);
        using var validLocation = await root.WriteAsync(HttpMethod.Put, path + "/profile", new ProfileRequest("Managed", "Profile",
            CountryId: ProfileLocationTestData.CountryId, AdministrativeAreaId: ProfileLocationTestData.AdministrativeAreaId,
            AdministrativeDistrictId: ProfileLocationTestData.AdministrativeDistrictId), profileVersion);
        Assert.AreEqual(HttpStatusCode.NoContent, validLocation.StatusCode);
        using var stale = await root.WriteAsync(HttpMethod.Put, path + "/status", new { disabled = true }, version); Assert.AreEqual(HttpStatusCode.PreconditionFailed, stale.StatusCode);
        using var disabled = await root.WriteAsync(HttpMethod.Put, path + "/status", new { disabled = true }, await root.ETagAsync(path)); Assert.AreEqual(HttpStatusCode.NoContent, disabled.StatusCode);
        using var blocked = await user.Client.GetAsync("/auth/v1/profile"); Assert.AreEqual(HttpStatusCode.Unauthorized, blocked.StatusCode);
        await user.CsrfAsync(); using var login = await user.Client.PostAsJsonAsync("/auth/v1/sessions", new LoginRequest(user.Registration.Email, user.Password)); Assert.AreEqual(HttpStatusCode.Unauthorized, login.StatusCode);
        using var enabled = await root.WriteAsync(HttpMethod.Put, path + "/status", new { disabled = false }, await root.ETagAsync(path)); Assert.AreEqual(HttpStatusCode.NoContent, enabled.StatusCode);
        await user.LoginAsync(); using var profile = await user.Client.GetAsync("/auth/v1/profile"); Assert.AreEqual(HttpStatusCode.OK, profile.StatusCode);
        var data = await profile.Content.ReadFromJsonAsync<JsonElement>(); Assert.AreEqual("Managed", data.GetProperty("firstName").GetString());
        using var revoked = await root.WriteAsync(HttpMethod.Post, path + "/sessions/revoke", null, await root.ETagAsync(path)); Assert.AreEqual(HttpStatusCode.NoContent, revoked.StatusCode);
        using var signedOut = await user.Client.GetAsync("/auth/v1/profile"); Assert.AreEqual(HttpStatusCode.Unauthorized, signedOut.StatusCode);
    }
    [TestMethod]
    public async Task ViewerCannotReadSensitiveProfileOrDisablePublicUser()
    {
        using var user = new PublicAuthFixture(); await user.RegisterAsync(); var identity = await user.Registration.UserAsync();
        using var root = new AdminAuthFixture(true); await root.LoginAsync();
        using var viewer = new AdminAuthFixture(); await root.InviteAsync(viewer, "00000000-0000-0000-0000-000000000002"); await viewer.AcceptAsync(); await viewer.LoginAsync();
        using var denied = await viewer.Client.GetAsync("/admin/v1/users/" + identity.Id); Assert.AreEqual(HttpStatusCode.Forbidden, denied.StatusCode);
        using var write = await viewer.WriteAsync(HttpMethod.Put, "/admin/v1/users/" + identity.Id + "/status", new { disabled = true }, "\"anything\""); Assert.AreEqual(HttpStatusCode.Forbidden, write.StatusCode);
    }
}

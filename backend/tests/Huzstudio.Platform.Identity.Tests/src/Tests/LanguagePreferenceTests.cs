using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Huzstudio.Platform.Identity.PublicApi;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
[TestCategory("PostgreSQL")]
public sealed class LanguagePreferenceTests
{
    [TestMethod]
    public async Task Language_is_personal_persistent_and_csrf_protected()
    {
        using var fixture = new PublicAuthFixture();
        using var anonymous = await fixture.Client.GetAsync("/auth/v1/preferences/language");
        Assert.AreEqual(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        await fixture.RegisterAsync(); await fixture.LoginAsync();
        Assert.AreEqual("auto", await ReadAsync(fixture.Client));
        fixture.Client.DefaultRequestHeaders.Remove("X-CSRF-Token");
        using var noCsrf = await fixture.Client.PutAsJsonAsync("/auth/v1/preferences/language", new LanguagePreference("tr"));
        Assert.AreEqual(HttpStatusCode.BadRequest, noCsrf.StatusCode);
        await fixture.CsrfAsync();
        foreach (string? language in new string?[] { null, "de", "TR", "", "<script>" })
        {
            using var invalid = await fixture.Client.PutAsJsonAsync("/auth/v1/preferences/language", new LanguagePreference(language));
            Assert.AreEqual(HttpStatusCode.BadRequest, invalid.StatusCode);
        }
        using var saved = await fixture.Client.PutAsJsonAsync("/auth/v1/preferences/language", new LanguagePreference("tr"));
        Assert.AreEqual(HttpStatusCode.NoContent, saved.StatusCode);
        Assert.AreEqual("tr", await ReadAsync(fixture.Client));
        using var other = new PublicAuthFixture(); await other.RegisterAsync(); await other.LoginAsync();
        Assert.AreEqual("auto", await ReadAsync(other.Client));
        await fixture.LoginAsync();
        Assert.AreEqual("tr", await ReadAsync(fixture.Client));
        using var automatic = await fixture.Client.PutAsJsonAsync("/auth/v1/preferences/language", new LanguagePreference("auto"));
        Assert.AreEqual(HttpStatusCode.NoContent, automatic.StatusCode);
        Assert.AreEqual("auto", await ReadAsync(fixture.Client));
    }

    [TestMethod]
    public async Task Dine_can_read_but_only_account_scope_can_write_and_revocation_is_immediate()
    {
        using var fixture = new PublicAuthFixture(); await fixture.RegisterAsync(); await fixture.LoginAsync();
        using var account = await BearerAsync(fixture, "local-test-a", "openid huzstudio.profile huzstudio.account");
        using var dine = await BearerAsync(fixture, DineIdentityPolicy.ClientId, "openid " + DineIdentityPolicy.Scope);
        using var profile = await BearerAsync(fixture, "local-test-a", "openid huzstudio.profile");
        using var saved = await account.PutAsJsonAsync("/auth/v1/preferences/language", new LanguagePreference("ru"));
        Assert.AreEqual(HttpStatusCode.NoContent, saved.StatusCode);
        Assert.AreEqual("ru", await ReadAsync(dine));
        Assert.AreEqual("ru", await ReadAsync(profile));
        using var forbiddenDine = await dine.PutAsJsonAsync("/auth/v1/preferences/language", new LanguagePreference("tr"));
        using var forbiddenProfile = await profile.PutAsJsonAsync("/auth/v1/preferences/language", new LanguagePreference("tr"));
        Assert.AreEqual(HttpStatusCode.Unauthorized, forbiddenDine.StatusCode);
        Assert.AreEqual(HttpStatusCode.Unauthorized, forbiddenProfile.StatusCode);
        using var logout = await fixture.Client.DeleteAsync("/auth/v1/sessions");
        Assert.AreEqual(HttpStatusCode.NoContent, logout.StatusCode);
        using var revoked = await dine.GetAsync("/auth/v1/preferences/language");
        Assert.AreEqual(HttpStatusCode.Unauthorized, revoked.StatusCode);
    }

    private static async Task<string?> ReadAsync(HttpClient client)
    {
        using var response = await client.GetAsync("/auth/v1/preferences/language");
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.IsTrue(response.Headers.CacheControl?.NoStore);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("language").GetString();
    }

    private static async Task<HttpClient> BearerAsync(PublicAuthFixture fixture, string clientId, string scope)
    {
        string verifier = PublicAuthFixture.Verifier();
        string redirect = clientId == DineIdentityPolicy.ClientId ? Environment.GetEnvironmentVariable("PUBLIC_DINE_REDIRECT")! : "http://127.0.0.1:5099/" + clientId;
        string code = await fixture.CodeAsync(clientId, verifier, redirect, scope);
        using var response = await fixture.Client.PostAsync("/connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = clientId,
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["code_verifier"] = verifier,
            ["redirect_uri"] = redirect
        }));
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var client = new HttpClient { BaseAddress = fixture.Client.BaseAddress };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", document.RootElement.GetProperty("access_token").GetString());
        return client;
    }
}

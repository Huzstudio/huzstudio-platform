using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Huzstudio.Platform.Identity.PublicApi;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
[TestCategory("PostgreSQL")]
public sealed class DineProductIntegrationTests
{
    [TestMethod]
    public async Task Product_token_has_its_own_audience_and_every_introspection_rechecks_mutable_session_state()
    {
        using var fixture = new PublicAuthFixture(); await fixture.RegisterAsync(); await fixture.LoginAsync();
        string token = await DineTokenAsync(fixture);
        var active = await IntrospectAsync(fixture.Client, token); Assert.IsTrue(active.GetProperty("active").GetBoolean());
        Assert.AreEqual(DineIdentityPolicy.Audience, active.GetProperty("aud").ValueKind == JsonValueKind.Array ? active.GetProperty("aud")[0].GetString() : active.GetProperty("aud").GetString());
        Assert.IsTrue(active.GetProperty("scope").GetString()!.Split(' ').Contains(DineIdentityPolicy.Scope));
        Assert.IsFalse(active.TryGetProperty(PublicAuthPolicy.StampClaim, out _));
        Assert.IsFalse(active.TryGetProperty(PublicAuthPolicy.SessionClaim, out _));
        using var request = new HttpRequestMessage(HttpMethod.Get, "/auth/v1/profile"); request.Headers.Authorization = new("Bearer", token);
        using var profile = await fixture.Client.SendAsync(request); Assert.AreEqual(HttpStatusCode.Unauthorized, profile.StatusCode);
        var account = await fixture.TokensAsync(); Assert.IsFalse((await IntrospectAsync(fixture.Client, account.GetProperty("access_token").GetString()!)).GetProperty("active").GetBoolean());
        await using var store = new IdentityStoreFixture<PublicUser, PublicIdentityDbContext>("PUBLIC_RUNTIME");
        var database = store.Services.GetRequiredService<PublicIdentityDbContext>();
        string subject = active.GetProperty("sub").GetString()!;
        await database.Users.Where(row => row.Id == subject).ExecuteUpdateAsync(set => set.SetProperty(row => row.Disabled, true));
        Assert.IsFalse((await IntrospectAsync(fixture.Client, token)).GetProperty("active").GetBoolean());
        await database.Users.Where(row => row.Id == subject).ExecuteUpdateAsync(set => set.SetProperty(row => row.Disabled, false));
        Assert.IsTrue((await IntrospectAsync(fixture.Client, token)).GetProperty("active").GetBoolean());
        await database.Users.Where(row => row.Id == subject).ExecuteUpdateAsync(set => set.SetProperty(row => row.FrozenAt, DateTimeOffset.UtcNow));
        Assert.IsFalse((await IntrospectAsync(fixture.Client, token)).GetProperty("active").GetBoolean());
        await database.Users.Where(row => row.Id == subject).ExecuteUpdateAsync(set => set.SetProperty(row => row.FrozenAt, (DateTimeOffset?)null));
        await database.Users.Where(row => row.Id == subject).ExecuteUpdateAsync(set => set.SetProperty(row => row.EmailConfirmed, false));
        Assert.IsFalse((await IntrospectAsync(fixture.Client, token)).GetProperty("active").GetBoolean());
        await database.Users.Where(row => row.Id == subject).ExecuteUpdateAsync(set => set.SetProperty(row => row.EmailConfirmed, true));
        await database.Users.Where(row => row.Id == subject).ExecuteUpdateAsync(set => set.SetProperty(row => row.DeletionRequestedAt, DateTimeOffset.UtcNow));
        Assert.IsFalse((await IntrospectAsync(fixture.Client, token)).GetProperty("active").GetBoolean());
        await database.Users.Where(row => row.Id == subject).ExecuteUpdateAsync(set => set.SetProperty(row => row.DeletionRequestedAt, (DateTimeOffset?)null));
        await database.Sessions.Where(row => row.UserId == subject).ExecuteUpdateAsync(set => set.SetProperty(row => row.RevokedAt, DateTimeOffset.UtcNow));
        Assert.IsFalse((await IntrospectAsync(fixture.Client, token)).GetProperty("active").GetBoolean());
    }

    [TestMethod]
    public async Task Dine_current_signout_revokes_the_shared_session_for_dine_auth_and_account()
    {
        using var fixture = new PublicAuthFixture(); await fixture.RegisterAsync(); await fixture.LoginAsync();
        string dineToken = await DineTokenAsync(fixture);
        string accountVerifier = PublicAuthFixture.Verifier();
        string accountCode = await fixture.CodeAsync(verifier: accountVerifier, scope: "openid huzstudio.profile huzstudio.account");
        using var accountExchange = await fixture.ExchangeAsync(accountCode, accountVerifier);
        Assert.AreEqual(HttpStatusCode.OK, accountExchange.StatusCode);
        var accountTokens = await accountExchange.Content.ReadFromJsonAsync<JsonElement>();
        string accountToken = accountTokens.GetProperty("access_token").GetString()!;

        using var activeAccountRequest = new HttpRequestMessage(HttpMethod.Get, "/auth/v1/profile");
        activeAccountRequest.Headers.Authorization = new("Bearer", accountToken);
        using var activeAccount = await fixture.Client.SendAsync(activeAccountRequest);
        Assert.AreEqual(HttpStatusCode.OK, activeAccount.StatusCode);
        Assert.IsTrue((await IntrospectAsync(fixture.Client, dineToken)).GetProperty("active").GetBoolean());

        using var signout = new HttpRequestMessage(HttpMethod.Delete, "/auth/v1/sessions/current");
        signout.Headers.Authorization = new("Bearer", dineToken);
        using var signedOut = await fixture.Client.SendAsync(signout);
        Assert.AreEqual(HttpStatusCode.NoContent, signedOut.StatusCode);

        Assert.IsFalse((await IntrospectAsync(fixture.Client, dineToken)).GetProperty("active").GetBoolean());
        using var authCookie = await fixture.Client.GetAsync("/auth/v1/profile");
        Assert.AreEqual(HttpStatusCode.Unauthorized, authCookie.StatusCode);
        using var accountRequest = new HttpRequestMessage(HttpMethod.Get, "/auth/v1/profile");
        accountRequest.Headers.Authorization = new("Bearer", accountToken);
        using var accountAfterSignout = await fixture.Client.SendAsync(accountRequest);
        Assert.AreEqual(HttpStatusCode.Unauthorized, accountAfterSignout.StatusCode);
    }

    [TestMethod]
    public async Task Account_current_signout_still_accepts_the_account_scope_bearer()
    {
        using var fixture = new PublicAuthFixture(); await fixture.RegisterAsync(); await fixture.LoginAsync();
        string verifier = PublicAuthFixture.Verifier();
        string code = await fixture.CodeAsync(verifier: verifier, scope: "openid huzstudio.profile huzstudio.account");
        using var exchange = await fixture.ExchangeAsync(code, verifier);
        Assert.AreEqual(HttpStatusCode.OK, exchange.StatusCode);
        var tokens = await exchange.Content.ReadFromJsonAsync<JsonElement>();
        using var signout = new HttpRequestMessage(HttpMethod.Delete, "/auth/v1/sessions/current");
        signout.Headers.Authorization = new("Bearer", tokens.GetProperty("access_token").GetString());
        using var response = await fixture.Client.SendAsync(signout);
        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);
        using var ended = await fixture.Client.GetAsync("/auth/v1/profile");
        Assert.AreEqual(HttpStatusCode.Unauthorized, ended.StatusCode);
    }

    [TestMethod]
    public async Task Product_access_requires_service_identity_current_membership_grant_and_mutation_role()
    {
        using var fixture = new PublicAuthFixture(); await fixture.RegisterAsync(); var user = await fixture.Registration.UserAsync();
        using var platform = PlatformClient();
        using var missing = await platform.PostAsJsonAsync("/internal/products/v1/dine/access", new { subject = user.Id, organizationId = Guid.NewGuid(), write = false });
        Assert.AreEqual(HttpStatusCode.Unauthorized, missing.StatusCode);
        platform.DefaultRequestHeaders.Add("X-Dine-Service-Key", Environment.GetEnvironmentVariable("DINE_SERVICE_KEY"));
        Guid requestId = Guid.NewGuid(); var payload = new { subject = user.Id, name = "Synthetic Dine organization", requestId };
        using var created = await platform.PostAsJsonAsync("/internal/products/v1/dine/organizations", payload); Assert.AreEqual(HttpStatusCode.Created, created.StatusCode);
        var organization = await created.Content.ReadFromJsonAsync<JsonElement>(); string id = organization.GetProperty("organizationId").GetString()!;
        using var repeated = await platform.PostAsJsonAsync("/internal/products/v1/dine/organizations", payload); Assert.AreEqual(HttpStatusCode.OK, repeated.StatusCode);
        Assert.AreEqual(id, (await repeated.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("organizationId").GetString());
        using var changed = await platform.PostAsJsonAsync("/internal/products/v1/dine/organizations", new { subject = user.Id, name = "Different name", requestId });
        Assert.AreEqual(HttpStatusCode.Conflict, changed.StatusCode);
        using var access = await platform.PostAsJsonAsync("/internal/products/v1/dine/access", new { subject = user.Id, organizationId = id, write = true }); Assert.AreEqual(HttpStatusCode.OK, access.StatusCode);
        using var foreign = await platform.PostAsJsonAsync("/internal/products/v1/dine/access", new { subject = Guid.NewGuid(), organizationId = id, write = false }); Assert.AreEqual(HttpStatusCode.NotFound, foreign.StatusCode);
        using var list = await platform.GetAsync("/internal/products/v1/dine/organizations?subject=" + user.Id + "&pageSize=1"); Assert.AreEqual(HttpStatusCode.OK, list.StatusCode);
        Assert.AreEqual(id, (await list.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("items")[0].GetProperty("organizationId").GetString());
        using var root = new AdminAuthFixture(true); await root.LoginAsync(); string path = "/admin/v1/organizations/" + id;
        using var second = new PublicAuthFixture(); await second.RegisterAsync(); string secondId = (await second.Registration.UserAsync()).Id;
        using var added = await root.WriteAsync(HttpMethod.Put, path + "/members/" + secondId, new { role = "Member" }, await root.ETagAsync(path)); Assert.AreEqual(HttpStatusCode.NoContent, added.StatusCode);
        using var read = await platform.PostAsJsonAsync("/internal/products/v1/dine/access", new { subject = secondId, organizationId = id, write = false }); Assert.AreEqual(HttpStatusCode.OK, read.StatusCode);
        using var denied = await platform.PostAsJsonAsync("/internal/products/v1/dine/access", new { subject = secondId, organizationId = id, write = true }); Assert.AreEqual(HttpStatusCode.Forbidden, denied.StatusCode);
        using var revoked = await root.WriteAsync(HttpMethod.Delete, path + "/products/dine", null, await root.ETagAsync(path)); Assert.AreEqual(HttpStatusCode.NoContent, revoked.StatusCode);
        using var after = await platform.PostAsJsonAsync("/internal/products/v1/dine/access", new { subject = user.Id, organizationId = id, write = false }); Assert.AreEqual(HttpStatusCode.NotFound, after.StatusCode);
    }

    [TestMethod]
    public async Task Organization_cursors_are_bound_to_subject_and_size_and_service_credentials_never_replace_admin_identity()
    {
        using var fixture = new PublicAuthFixture(); await fixture.RegisterAsync(); string subject = (await fixture.Registration.UserAsync()).Id;
        using var platform = PlatformClient(); platform.DefaultRequestHeaders.Add("X-Dine-Service-Key", Environment.GetEnvironmentVariable("DINE_SERVICE_KEY"));
        for (int index = 0; index < 2; index++)
        {
            using var created = await platform.PostAsJsonAsync("/internal/products/v1/dine/organizations", new { subject, name = "Synthetic paged org " + index, requestId = Guid.NewGuid() });
            Assert.AreEqual(HttpStatusCode.Created, created.StatusCode);
            using var located = await platform.GetAsync(created.Headers.Location); Assert.AreEqual(HttpStatusCode.OK, located.StatusCode);
        }
        string start = "/internal/products/v1/dine/organizations?subject=" + subject + "&pageSize=1";
        using var first = await platform.GetAsync(start); Assert.AreEqual(HttpStatusCode.OK, first.StatusCode);
        var page = await first.Content.ReadFromJsonAsync<JsonElement>(); string cursor = page.GetProperty("nextCursor").GetString()!;
        using var second = await platform.GetAsync(start + "&cursor=" + Uri.EscapeDataString(cursor)); Assert.AreEqual(HttpStatusCode.OK, second.StatusCode);
        var next = await second.Content.ReadFromJsonAsync<JsonElement>(); Assert.AreNotEqual(page.GetProperty("items")[0].GetProperty("organizationId").GetString(), next.GetProperty("items")[0].GetProperty("organizationId").GetString());
        Assert.AreEqual(JsonValueKind.Null, next.GetProperty("nextCursor").ValueKind);
        foreach (string path in new[]
        {
            start + "&cursor=invalid", start.Replace("pageSize=1", "pageSize=2", StringComparison.Ordinal) + "&cursor=" + Uri.EscapeDataString(cursor),
            start.Replace(subject, Guid.NewGuid().ToString(), StringComparison.Ordinal) + "&cursor=" + Uri.EscapeDataString(cursor), start + "&subject=" + subject, start + "&unknown=true"
        })
        { using var invalid = await platform.GetAsync(path); Assert.AreEqual(HttpStatusCode.BadRequest, invalid.StatusCode); }
        using var admin = await platform.GetAsync("/internal/admin/v1/platform/organizations"); Assert.AreEqual(HttpStatusCode.Unauthorized, admin.StatusCode);
        platform.DefaultRequestHeaders.Remove("X-Dine-Service-Key"); platform.DefaultRequestHeaders.Add("X-Dine-Service-Key", new string('x', 48));
        using var wrong = await platform.GetAsync(start); Assert.AreEqual(HttpStatusCode.Unauthorized, wrong.StatusCode);
    }

    private static HttpClient PlatformClient() => new() { BaseAddress = new Uri(Environment.GetEnvironmentVariable("PLATFORM_BASE_URL")!), Timeout = TimeSpan.FromSeconds(10) };
    private static async Task<string> DineTokenAsync(PublicAuthFixture fixture)
    {
        string verifier = PublicAuthFixture.Verifier(); string redirect = Environment.GetEnvironmentVariable("PUBLIC_DINE_REDIRECT")!;
        string code = await fixture.CodeAsync(DineIdentityPolicy.ClientId, verifier, redirect, "openid " + DineIdentityPolicy.Scope);
        using var response = await fixture.Client.PostAsync("/connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = DineIdentityPolicy.ClientId,
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["code_verifier"] = verifier,
            ["redirect_uri"] = redirect
        }));
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.IsFalse(body.TryGetProperty("refresh_token", out _));
        return body.GetProperty("access_token").GetString()!;
    }
    private static async Task<JsonElement> IntrospectAsync(HttpClient client, string token)
    {
        using var response = await client.PostAsync("/connect/introspect", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = DineIdentityPolicy.Audience,
            ["client_secret"] = Environment.GetEnvironmentVariable("PUBLIC_DINE_RESOURCE_SECRET")!,
            ["token"] = token
        }));
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }
}

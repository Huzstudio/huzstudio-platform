using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Huzstudio.Platform.Identity.PublicApi;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.AspNetCore.Identity;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
[TestCategory("PostgreSQL")]
public sealed class PublicAuthenticationTests
{
    [TestMethod]
    public async Task ImportedBcryptLoginUpgradesHashWithoutChangingCredentialsOrBypassingChecks()
    {
        using var fixture = new PublicAuthFixture();
        await fixture.RegisterAsync();
        string imported = ImportedPublicPasswordHasher.LegacyPrefix + BCrypt.Net.BCrypt.HashPassword(fixture.Password, 4);
        await fixture.Registration.ChangeUserAsync(user => user.PasswordHash = imported);
        await fixture.CsrfAsync();
        using var rejected = await fixture.Client.PostAsJsonAsync("/auth/v1/sessions", new LoginRequest(fixture.Registration.Email, "Synthetic-wrong-import-password!"));
        Assert.AreEqual(HttpStatusCode.Unauthorized, rejected.StatusCode);
        Assert.AreEqual(imported, (await fixture.Registration.UserAsync()).PasswordHash);
        await fixture.LoginAsync();
        string upgraded = (await fixture.Registration.UserAsync()).PasswordHash!;
        Assert.IsFalse(upgraded.StartsWith(ImportedPublicPasswordHasher.LegacyPrefix, StringComparison.Ordinal));
        Assert.AreEqual(PasswordVerificationResult.Success, new PasswordHasher<PublicUser>().VerifyHashedPassword(new PublicUser(), upgraded, fixture.Password));
    }
    [TestMethod]
    public async Task Current_signout_requires_csrf_and_keeps_other_sessions_active()
    {
        using var fixture = new PublicAuthFixture(); await fixture.RegisterAsync(); await fixture.LoginAsync();
        using var other = new HttpClient(new HttpClientHandler { UseCookies = true, CookieContainer = new CookieContainer() }) { BaseAddress = fixture.Client.BaseAddress };
        using var anonymousCsrf = await other.GetAsync("/auth/v1/csrf");
        var anonymous = JsonSerializer.Deserialize<JsonElement>(await anonymousCsrf.Content.ReadAsStringAsync());
        other.DefaultRequestHeaders.Add("X-CSRF-Token", anonymous.GetProperty("token").GetString());
        using var login = await other.PostAsJsonAsync("/auth/v1/sessions", new LoginRequest(fixture.Registration.Email, fixture.Password));
        Assert.AreEqual(HttpStatusCode.NoContent, login.StatusCode);
        fixture.Client.DefaultRequestHeaders.Remove("X-CSRF-Token");
        using var noCsrf = await fixture.Client.DeleteAsync("/auth/v1/sessions/current");
        Assert.AreEqual(HttpStatusCode.BadRequest, noCsrf.StatusCode);
        await fixture.CsrfAsync();
        using var signedOut = await fixture.Client.DeleteAsync("/auth/v1/sessions/current");
        Assert.AreEqual(HttpStatusCode.NoContent, signedOut.StatusCode);
        using var ended = await fixture.Client.GetAsync("/auth/v1/profile");
        Assert.AreEqual(HttpStatusCode.Unauthorized, ended.StatusCode);
        using var retained = await other.GetAsync("/auth/v1/profile");
        Assert.AreEqual(HttpStatusCode.OK, retained.StatusCode);
    }
    [TestMethod]
    public async Task Pending_accounts_cannot_login_recover_or_read_profile_and_login_requires_csrf()
    {
        using var fixture = new PublicAuthFixture(); await fixture.RegisterAsync(confirm: false);
        using var noCsrf = await fixture.Client.PostAsJsonAsync("/auth/v1/sessions", new LoginRequest(fixture.Registration.Email, fixture.Registration.InitialPassword));
        Assert.AreEqual(HttpStatusCode.BadRequest, noCsrf.StatusCode);
        await fixture.CsrfAsync();
        using var pending = await fixture.Client.PostAsJsonAsync("/auth/v1/sessions", new LoginRequest(fixture.Registration.Email, fixture.Registration.InitialPassword));
        Assert.AreEqual(HttpStatusCode.Unauthorized, pending.StatusCode);
        using var reset = await fixture.Client.PostAsJsonAsync("/auth/v1/password-resets", new PasswordResetRequest(fixture.Registration.Email));
        Assert.AreEqual(HttpStatusCode.Accepted, reset.StatusCode);
        await Task.Delay(1200); Assert.IsFalse(fixture.Registration.Messages().Any(message => message.Purpose == "password-reset"));
        using var profile = await fixture.Client.GetAsync("/auth/v1/profile"); Assert.AreEqual(HttpStatusCode.Unauthorized, profile.StatusCode);
    }
    [TestMethod]
    public async Task Cookie_login_sso_two_clients_pkce_exchange_and_revocation_work()
    {
        using var fixture = new PublicAuthFixture(); await fixture.RegisterAsync(); await fixture.LoginAsync();
        string verifier = PublicAuthFixture.Verifier(); string code = await fixture.CodeAsync(verifier: verifier);
        using var exchanged = await fixture.ExchangeAsync(code, verifier); Assert.AreEqual(HttpStatusCode.OK, exchanged.StatusCode);
        var tokens = JsonSerializer.Deserialize<JsonElement>(await exchanged.Content.ReadAsStringAsync());
        Assert.IsTrue(tokens.TryGetProperty("id_token", out _)); Assert.IsTrue(tokens.TryGetProperty("refresh_token", out var refresh));
        Assert.IsNotNull(await fixture.CodeAsync("local-test-b"));
        using var bearer = new HttpClient { BaseAddress = fixture.Client.BaseAddress };
        bearer.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.GetProperty("access_token").GetString());
        using var profile = await bearer.GetAsync("/auth/v1/profile"); Assert.AreEqual(HttpStatusCode.OK, profile.StatusCode);
        using var revoked = await fixture.Client.DeleteAsync("/auth/v1/sessions"); Assert.AreEqual(HttpStatusCode.NoContent, revoked.StatusCode);
        using var cookieRejected = await fixture.Client.GetAsync("/auth/v1/profile"); Assert.AreEqual(HttpStatusCode.Unauthorized, cookieRejected.StatusCode);
        using var tokenRejected = await bearer.GetAsync("/auth/v1/profile"); Assert.AreEqual(HttpStatusCode.Unauthorized, tokenRejected.StatusCode);
        using var refreshRejected = await fixture.RefreshAsync(refresh.GetString()!); Assert.AreEqual(HttpStatusCode.BadRequest, refreshRejected.StatusCode);
        using var replay = await fixture.ExchangeAsync(code, verifier); Assert.AreEqual(HttpStatusCode.BadRequest, replay.StatusCode);
    }
    [TestMethod]
    public async Task Refresh_rotates_and_old_refresh_is_rejected()
    {
        using var fixture = new PublicAuthFixture(); await fixture.RegisterAsync(); await fixture.LoginAsync(); var tokens = await fixture.TokensAsync();
        string refresh = tokens.GetProperty("refresh_token").GetString()!;
        using var renewed = await fixture.RefreshAsync(refresh); Assert.AreEqual(HttpStatusCode.OK, renewed.StatusCode);
        var rotated = JsonSerializer.Deserialize<JsonElement>(await renewed.Content.ReadAsStringAsync());
        Assert.AreNotEqual(refresh, rotated.GetProperty("refresh_token").GetString());
        using var replay = await fixture.RefreshAsync(refresh); Assert.AreEqual(HttpStatusCode.BadRequest, replay.StatusCode);
    }
    [TestMethod]
    public async Task Wrong_pkce_wrong_client_redirect_and_password_grant_are_rejected()
    {
        using var fixture = new PublicAuthFixture(); await fixture.RegisterAsync(); await fixture.LoginAsync();
        string verifier = PublicAuthFixture.Verifier(); string code = await fixture.CodeAsync(verifier: verifier);
        using var wrong = await fixture.ExchangeAsync(code, PublicAuthFixture.Verifier()); Assert.AreEqual(HttpStatusCode.BadRequest, wrong.StatusCode);
        string second = await fixture.CodeAsync(verifier: verifier);
        using var wrongClient = await fixture.ExchangeAsync(second, verifier, "local-test-b"); Assert.AreEqual(HttpStatusCode.BadRequest, wrongClient.StatusCode);
        using var redirect = await fixture.Client.GetAsync("/connect/authorize?client_id=local-test-a&redirect_uri=https%3A%2F%2Fevil.example%2F&response_type=code&scope=openid");
        Assert.AreEqual(HttpStatusCode.BadRequest, redirect.StatusCode); Assert.IsNull(redirect.Headers.Location);
        using var password = await fixture.Client.PostAsync("/connect/token", new FormUrlEncodedContent(new Dictionary<string, string> { ["grant_type"] = "password", ["client_id"] = "local-test-a" }));
        Assert.AreEqual(HttpStatusCode.BadRequest, password.StatusCode);
        using var admin = new HttpClient { BaseAddress = new Uri(Environment.GetEnvironmentVariable("ADMIN_BASE_URL")!) };
        using var rejected = await admin.PostAsJsonAsync("/auth/v1/sessions", new LoginRequest(fixture.Registration.Email, fixture.Password));
        Assert.AreEqual(HttpStatusCode.NotFound, rejected.StatusCode);
    }
    [TestMethod]
    public async Task Five_failed_logins_lock_account_even_for_correct_password()
    {
        using var fixture = new PublicAuthFixture(); await fixture.RegisterAsync(); await fixture.CsrfAsync();
        for (int attempt = 0; attempt < 5; attempt++)
        {
            using var failed = await fixture.Client.PostAsJsonAsync("/auth/v1/sessions", new LoginRequest(fixture.Registration.Email, "Wrong-synthetic-password-123!"));
            Assert.AreEqual(HttpStatusCode.Unauthorized, failed.StatusCode);
        }
        using var correct = await fixture.Client.PostAsJsonAsync("/auth/v1/sessions", new LoginRequest(fixture.Registration.Email, fixture.Password));
        Assert.AreEqual(HttpStatusCode.Unauthorized, correct.StatusCode);
        Assert.IsTrue((await fixture.Registration.UserAsync()).LockoutEnd > DateTimeOffset.UtcNow);
    }
    [TestMethod]
    public async Task Reset_is_single_use_and_revokes_old_cookie_and_refresh()
    {
        using var fixture = new PublicAuthFixture(); await fixture.RegisterAsync(); await fixture.LoginAsync(); var tokens = await fixture.TokensAsync();
        using var requested = await fixture.Client.PostAsJsonAsync("/auth/v1/password-resets", new PasswordResetRequest(fixture.Registration.Email));
        Assert.AreEqual(HttpStatusCode.Accepted, requested.StatusCode); var message = await fixture.MessageAsync("password-reset");
        string password = "New-owner-password-" + Guid.NewGuid().ToString("N");
        var body = new CompletePasswordResetRequest(message.UserId, message.Token, password);
        using var reset = await fixture.Client.PostAsJsonAsync("/auth/v1/password-resets/complete", body); Assert.AreEqual(HttpStatusCode.NoContent, reset.StatusCode);
        using var replay = await fixture.Client.PostAsJsonAsync("/auth/v1/password-resets/complete", body); Assert.AreEqual(HttpStatusCode.BadRequest, replay.StatusCode);
        using var profile = await fixture.Client.GetAsync("/auth/v1/profile"); Assert.AreEqual(HttpStatusCode.Unauthorized, profile.StatusCode);
        using var refresh = await fixture.RefreshAsync(tokens.GetProperty("refresh_token").GetString()!); Assert.AreEqual(HttpStatusCode.BadRequest, refresh.StatusCode);
        await fixture.CsrfAsync();
        using var login = await fixture.Client.PostAsJsonAsync("/auth/v1/sessions", new LoginRequest(fixture.Registration.Email, password)); Assert.AreEqual(HttpStatusCode.NoContent, login.StatusCode);
    }
    [TestMethod]
    public async Task Email_change_requires_password_new_mail_confirmation_and_invalidates_old_session()
    {
        using var fixture = new PublicAuthFixture(); await fixture.RegisterAsync(); await fixture.LoginAsync();
        string email = Guid.NewGuid().ToString("N") + "@example.invalid";
        using var requested = await fixture.Client.PostAsJsonAsync("/auth/v1/email-changes", new ChangeEmailRequest(email, fixture.Password)); Assert.AreEqual(HttpStatusCode.Accepted, requested.StatusCode);
        Assert.AreEqual(fixture.Registration.Email, (await fixture.Registration.UserAsync()).Email);
        ConfirmationMessage? message = null;
        for (int attempt = 0; attempt < 100 && message is null; attempt++)
        {
            message = Directory.EnumerateFiles(fixture.Registration.Mailbox, "*.json").Select(file => JsonSerializer.Deserialize<ConfirmationMessage>(File.ReadAllText(file)))
                .FirstOrDefault(row => row?.Email == email && row.Purpose == "email-change");
            if (message is null) { await Task.Delay(100); }
        }
        Assert.IsNotNull(message);
        using var confirmed = await fixture.Client.PostAsJsonAsync("/auth/v1/email-changes/complete", new CompleteEmailChangeRequest(message.UserId, message.Token)); Assert.AreEqual(HttpStatusCode.NoContent, confirmed.StatusCode);
        using var profile = await fixture.Client.GetAsync("/auth/v1/profile"); Assert.AreEqual(HttpStatusCode.Unauthorized, profile.StatusCode);
        await fixture.CsrfAsync();
        using var login = await fixture.Client.PostAsJsonAsync("/auth/v1/sessions", new LoginRequest(email, fixture.Password)); Assert.AreEqual(HttpStatusCode.NoContent, login.StatusCode);
    }
    [TestMethod]
    public async Task Password_change_revokes_session_and_old_password_no_longer_works()
    {
        using var fixture = new PublicAuthFixture(); await fixture.RegisterAsync(); await fixture.LoginAsync();
        string updated = "Changed-owner-password-" + Guid.NewGuid().ToString("N");
        using var response = await fixture.Client.PostAsJsonAsync("/auth/v1/password-changes", new ChangePasswordRequest(fixture.Password, updated));
        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);
        using var profile = await fixture.Client.GetAsync("/auth/v1/profile"); Assert.AreEqual(HttpStatusCode.Unauthorized, profile.StatusCode);
        await fixture.CsrfAsync();
        using var old = await fixture.Client.PostAsJsonAsync("/auth/v1/sessions", new LoginRequest(fixture.Registration.Email, fixture.Password)); Assert.AreEqual(HttpStatusCode.Unauthorized, old.StatusCode);
        using var current = await fixture.Client.PostAsJsonAsync("/auth/v1/sessions", new LoginRequest(fixture.Registration.Email, updated)); Assert.AreEqual(HttpStatusCode.NoContent, current.StatusCode);
        string log = await File.ReadAllTextAsync(Environment.GetEnvironmentVariable("PUBLIC_LOG_PATH")!);
        Assert.IsFalse(log.Contains(updated, StringComparison.Ordinal)); Assert.IsFalse(log.Contains(fixture.Registration.Email, StringComparison.Ordinal));
    }
    [TestMethod]
    public async Task Profile_scope_cannot_manage_sessions_and_session_ids_are_owner_bound()
    {
        using var fixture = new PublicAuthFixture(); await fixture.RegisterAsync(); await fixture.LoginAsync(); var tokens = await fixture.TokensAsync();
        using var bearer = new HttpClient { BaseAddress = fixture.Client.BaseAddress };
        bearer.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.GetProperty("access_token").GetString());
        using var scopeDenied = await bearer.GetAsync("/auth/v1/sessions"); Assert.AreEqual(HttpStatusCode.Unauthorized, scopeDenied.StatusCode);
        using var sessions = await fixture.Client.GetAsync("/auth/v1/sessions");
        var list = JsonSerializer.Deserialize<JsonElement>(await sessions.Content.ReadAsStringAsync()); string id = list[0].GetProperty("id").GetString()!;
        using var other = new PublicAuthFixture(); await other.RegisterAsync(); await other.LoginAsync();
        using var denied = await other.Client.DeleteAsync("/auth/v1/sessions/" + id); Assert.AreEqual(HttpStatusCode.NotFound, denied.StatusCode);
        using var revoked = await fixture.Client.DeleteAsync("/auth/v1/sessions/" + id); Assert.AreEqual(HttpStatusCode.NoContent, revoked.StatusCode);
        using var rejected = await bearer.GetAsync("/auth/v1/profile"); Assert.AreEqual(HttpStatusCode.Unauthorized, rejected.StatusCode);
        using var own = await other.Client.GetAsync("/auth/v1/profile"); Assert.AreEqual(HttpStatusCode.OK, own.StatusCode);
    }

}

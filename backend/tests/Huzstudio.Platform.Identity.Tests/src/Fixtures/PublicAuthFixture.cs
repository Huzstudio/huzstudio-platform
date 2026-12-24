using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Huzstudio.Platform.Identity.PublicApi;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.Platform.Identity.Tests;

internal sealed class PublicAuthFixture : IDisposable
{
    internal PublicRegistrationFixture Registration { get; } = new();
    internal HttpClient Client { get; }
    internal string Password => Registration.FinalPassword;
    internal PublicAuthFixture()
    {
        Client = new HttpClient(new HttpClientHandler { UseCookies = true, CookieContainer = new CookieContainer(), AllowAutoRedirect = false })
        { BaseAddress = Registration.Client.BaseAddress, Timeout = TimeSpan.FromSeconds(10) };
    }
    internal async Task RegisterAsync(bool confirm = true)
    {
        using var registered = await Registration.RegisterAsync(); Assert.AreEqual(HttpStatusCode.Accepted, registered.StatusCode);
        if (confirm)
        {
            var message = await Registration.WaitForMessageAsync();
            using var confirmed = await Registration.ConfirmAsync(message); Assert.AreEqual(HttpStatusCode.NoContent, confirmed.StatusCode);
        }
    }
    internal async Task CsrfAsync()
    {
        Client.DefaultRequestHeaders.Remove("X-CSRF-Token");
        using var response = await Client.GetAsync("/auth/v1/csrf"); Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Client.DefaultRequestHeaders.Add("X-CSRF-Token", body.RootElement.GetProperty("token").GetString());
    }
    internal async Task LoginAsync()
    {
        await CsrfAsync();
        using var result = await Client.PostAsJsonAsync("/auth/v1/sessions", new LoginRequest(Registration.Email, Password));
        Assert.AreEqual(HttpStatusCode.NoContent, result.StatusCode);
        Assert.IsTrue(result.Headers.GetValues("Set-Cookie").Any(value => value.Contains("httponly", StringComparison.OrdinalIgnoreCase) && !value.Contains("domain=", StringComparison.OrdinalIgnoreCase)));
        await CsrfAsync();
    }
    internal static string Verifier() => WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
    internal async Task<string> CodeAsync(string client = "local-test-a", string? verifier = null, string? redirect = null, string? scope = null)
    {
        verifier ??= Verifier();
        string url = QueryHelpers.AddQueryString("/connect/authorize", new Dictionary<string, string?>
        {
            ["client_id"] = client,
            ["redirect_uri"] = redirect ?? "http://127.0.0.1:5099/" + client,
            ["response_type"] = "code",
            ["scope"] = scope ?? "openid offline_access huzstudio.profile",
            ["state"] = "synthetic-state",
            ["nonce"] = "synthetic-nonce",
            ["code_challenge"] = WebEncoders.Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier))),
            ["code_challenge_method"] = "S256"
        });
        using var result = await Client.GetAsync(url);
        Assert.AreEqual(HttpStatusCode.Redirect, result.StatusCode);
        var query = QueryHelpers.ParseQuery(result.Headers.Location!.Query);
        Assert.IsFalse(query.ContainsKey("error"), "Authorization did not issue a code.");
        Assert.AreEqual("synthetic-state", query["state"].ToString());
        return query["code"].ToString();
    }
    internal Task<HttpResponseMessage> ExchangeAsync(string code, string verifier, string client = "local-test-a") => Client.PostAsync("/connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
    { ["client_id"] = client, ["grant_type"] = "authorization_code", ["code"] = code, ["code_verifier"] = verifier, ["redirect_uri"] = "http://127.0.0.1:5099/" + client }));
    internal Task<HttpResponseMessage> RefreshAsync(string refresh, string client = "local-test-a") => Client.PostAsync("/connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
    { ["client_id"] = client, ["grant_type"] = "refresh_token", ["refresh_token"] = refresh }));
    internal async Task<JsonElement> TokensAsync()
    {
        string verifier = Verifier(); string code = await CodeAsync(verifier: verifier);
        using var response = await ExchangeAsync(code, verifier); Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        return JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync());
    }
    internal async Task<ConfirmationMessage> MessageAsync(string purpose)
    {
        for (int attempt = 0; attempt < 100; attempt++)
        {
            var message = Registration.Messages().FirstOrDefault(message => message.Purpose == purpose);
            if (message is not null) { return message; }
            await Task.Delay(100);
        }
        throw new AssertFailedException("Expected purpose-specific local message.");
    }
    public void Dispose() { Client.Dispose(); Registration.Dispose(); }
}

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Huzstudio.Platform.Identity.AdminApi;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.Platform.Identity.Tests;

internal sealed class AdminAuthFixture : IDisposable
{
    internal HttpClient Client { get; }
    internal string Email { get; set; } = Guid.NewGuid().ToString("N") + "@example.invalid";
    internal string Password { get; set; } = "Synthetic!9-" + Guid.NewGuid().ToString("N");
    internal string UserId { get; set; } = "";
    internal AdminAuthFixture(bool root = false)
    {
        string? address = Environment.GetEnvironmentVariable("ADMIN_BASE_URL");
        if (address is null) { Assert.Inconclusive("Run the isolated identity verification script."); }
        Client = new(new HttpClientHandler { CookieContainer = new CookieContainer(), AllowAutoRedirect = false })
        { BaseAddress = new Uri(address), Timeout = TimeSpan.FromSeconds(15) };
        if (root)
        {
            Email = Environment.GetEnvironmentVariable("ADMIN_ROOT_EMAIL")!;
            Password = Environment.GetEnvironmentVariable("ADMIN_ROOT_PASSWORD")!;
            UserId = Environment.GetEnvironmentVariable("ADMIN_ROOT_ID")!;
        }
    }
    internal async Task CsrfAsync()
    {
        Client.DefaultRequestHeaders.Remove("X-CSRF-Token");
        using var response = await Client.GetAsync("/admin-auth/v1/csrf"); response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Client.DefaultRequestHeaders.Add("X-CSRF-Token", body.GetProperty("token").GetString());
    }
    internal async Task<HttpResponseMessage> TryLoginAsync(string? password = null)
    {
        await CsrfAsync();
        return await Client.PostAsJsonAsync("/admin-auth/v1/sessions", new AdminLoginRequest(Email, password ?? Password));
    }
    internal async Task LoginAsync()
    {
        using var response = await TryLoginAsync(); Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);
        await CsrfAsync();
    }
    internal async Task InviteAsync(AdminAuthFixture target, params string[] roles)
    {
        using var response = await Client.PostAsJsonAsync("/admin/v1/administrators", new InviteAdministratorRequest(target.Email, "Synthetic", "Administrator", roles));
        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        target.UserId = (await response.Content.ReadFromJsonAsync<AdminCreatedResponse>())!.Id;
    }
    internal async Task<AdminDeliveryMessage> MessageAsync(string purpose)
    {
        string mailbox = Path.Combine(Environment.GetEnvironmentVariable("ADMIN_LOCAL_DELIVERY_ROOT")!, "mailbox");
        for (int attempt = 0; attempt < 100; attempt++)
        {
            var message = Directory.EnumerateFiles(mailbox, "*.json").Select(file => JsonSerializer.Deserialize<AdminDeliveryMessage>(File.ReadAllText(file)))
                .FirstOrDefault(message => message?.Email == Email && message.Purpose == purpose);
            if (message is not null) { return message; }
            await Task.Delay(100);
        }
        throw new AssertFailedException("Expected an admin-only local message.");
    }
    internal async Task AcceptAsync()
    {
        var message = await MessageAsync("invitation");
        using var response = await Client.PostAsJsonAsync("/admin-auth/v1/invitations/accept", new AdminChallengeRequest(UserId, message.Token, Password));
        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode); Assert.IsFalse(response.Headers.Contains("Set-Cookie"));
    }
    internal async Task<string> ETagAsync(string path)
    {
        using var response = await Client.GetAsync(path); response.EnsureSuccessStatusCode(); return response.Headers.ETag!.ToString();
    }
    internal async Task<HttpResponseMessage> WriteAsync(HttpMethod method, string path, object? data, string? etag)
    {
        using var request = new HttpRequestMessage(method, path);
        if (data is not null) { request.Content = JsonContent.Create(data); }
        if (etag is not null) { request.Headers.TryAddWithoutValidation("If-Match", etag); }
        return await Client.SendAsync(request);
    }
    internal async Task<string> RoleAsync(params string[] permissions)
    {
        using var response = await Client.PostAsJsonAsync("/admin/v1/roles", new AdminRoleRequest("Test" + Guid.NewGuid().ToString("N"), "Synthetic role", permissions));
        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode); return (await response.Content.ReadFromJsonAsync<AdminCreatedResponse>())!.Id;
    }
    public void Dispose() => Client.Dispose();
}

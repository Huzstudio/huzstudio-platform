using System.Net.Http.Json;
using System.Text.Json;
using Huzstudio.Platform.Identity.PublicApi;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.Platform.Identity.Tests;

internal sealed class PublicRegistrationFixture : IDisposable
{
    internal HttpClient Client { get; }
    internal string Mailbox { get; }
    internal string Email { get; } = Guid.NewGuid().ToString("N") + "@example.invalid";
    internal string InitialPassword { get; } = "Initial!9-" + Guid.NewGuid().ToString("N");
    internal string FinalPassword { get; } = "Confirmed!8-" + Guid.NewGuid().ToString("N");

    internal PublicRegistrationFixture()
    {
        string? address = Environment.GetEnvironmentVariable("PUBLIC_BASE_URL");
        string? root = Environment.GetEnvironmentVariable("PUBLIC_LOCAL_DELIVERY_ROOT");
        if (address is null || root is null) { Assert.Inconclusive("Run the isolated identity verification script."); }
        Client = new(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
        {
            BaseAddress = new Uri(address),
            Timeout = TimeSpan.FromSeconds(10)
        };
        Mailbox = Path.Combine(root, "mailbox");
    }
    internal Task<HttpResponseMessage> RegisterAsync() => Client.PostAsJsonAsync("/auth/v1/registrations", new RegisterRequest(Email, InitialPassword, "Local", "Tester"));
    internal Task<HttpResponseMessage> ConfirmAsync(ConfirmationMessage message, string? token = null) =>
        Client.PostAsJsonAsync("/auth/v1/email-confirmations", new ConfirmEmailRequest(message.UserId, token ?? message.Token, FinalPassword));
    internal ConfirmationMessage[] Messages() => Directory.EnumerateFiles(Mailbox, "*.json")
        .Select(file => JsonSerializer.Deserialize<ConfirmationMessage>(File.ReadAllText(file)))
        .Where(message => message?.Email == Email).Select(message => message!).ToArray();
    internal async Task<ConfirmationMessage> WaitForMessageAsync(string? differentFrom = null)
    {
        for (int attempt = 0; attempt < 100; attempt++)
        {
            ConfirmationMessage? found = Messages().FirstOrDefault(message => message.Token != differentFrom);
            if (found is not null) { return found; }
            await Task.Delay(100);
        }
        throw new AssertFailedException("Local confirmation delivery did not complete.");
    }
    internal async Task<PublicUser> UserAsync()
    {
        await using var store = new IdentityStoreFixture<PublicUser, PublicIdentityDbContext>("PUBLIC_RUNTIME");
        var user = await store.Services.GetRequiredService<UserManager<PublicUser>>().FindByEmailAsync(Email);
        Assert.IsNotNull(user);
        return user;
    }
    internal async Task ChangeUserAsync(Action<PublicUser> change)
    {
        await using var store = new IdentityStoreFixture<PublicUser, PublicIdentityDbContext>("PUBLIC_RUNTIME");
        var manager = store.Services.GetRequiredService<UserManager<PublicUser>>();
        var user = await manager.FindByEmailAsync(Email);
        Assert.IsNotNull(user);
        change(user);
        Assert.IsTrue((await manager.UpdateAsync(user)).Succeeded);
    }
    internal async Task AssertNoSessionOrSecretsAsync(HttpResponseMessage response)
    {
        Assert.IsFalse(response.Headers.Contains("Set-Cookie"));
        string body = await response.Content.ReadAsStringAsync();
        Assert.IsFalse(body.Contains(Email, StringComparison.Ordinal));
        Assert.IsFalse(body.Contains(InitialPassword, StringComparison.Ordinal));
        Assert.IsFalse(body.Contains(FinalPassword, StringComparison.Ordinal));
        Assert.IsFalse(body.Contains("accessToken", StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(body.Contains("refreshToken", StringComparison.OrdinalIgnoreCase));
        foreach (var message in Messages()) { Assert.IsFalse(body.Contains(message.Token, StringComparison.Ordinal)); }
    }
    public void Dispose() => Client.Dispose();
}

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.AspNetCore.Tests;

[TestClass]
public sealed class TurnstileTests
{
    private static WebApplication Create(TurnstileHttpHandler handler)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Turnstile:Enabled"] = "true",
            ["Turnstile:SiteKey"] = "synthetic-site-key",
            ["Turnstile:SecretKey"] = "synthetic-secret",
            ["Turnstile:AllowedHostnames:0"] = "admin.example.invalid"
        });
        builder.Services.AddHuzstudioApi();
        builder.Services.AddHuzstudioTurnstile(builder.Configuration, builder.Environment);
        builder.Services.AddHttpClient("Huzstudio.Turnstile").ConfigurePrimaryHttpMessageHandler(() => handler);
        var app = builder.Build();
        app.UseHuzstudioApi(); app.UseRouting();
        app.MapPost("/form", () => Results.NoContent()).RequireHuzstudioTurnstile("test_form");
        app.MapGet("/configuration", (HttpContext context) => context.RequestServices.HuzstudioTurnstileConfiguration());
        return app;
    }
    [TestMethod]
    [DataRow("valid", 204)]
    [DataRow("action", 400)]
    [DataRow("hostname", 400)]
    [DataRow("invalid", 400)]
    [DataRow("expired", 400)]
    [DataRow("future", 400)]
    [DataRow("outage", 503)]
    [DataRow("malformed", 503)]
    [DataRow("oversized", 503)]
    [DataRow("timeout", 503)]
    public async Task VerificationBindsActionHostnameAndTimeAndFailsClosed(string scenario, int expected)
    {
        using var handler = new TurnstileHttpHandler(scenario); await using var app = Create(handler); await app.StartAsync();
        using var client = app.GetTestClient(); client.DefaultRequestHeaders.Add("X-Turnstile-Token", "synthetic-token");
        using var result = await client.PostAsync("/form", null); Assert.AreEqual(expected, (int)result.StatusCode);
        Assert.IsFalse((await result.Content.ReadAsStringAsync()).Contains("synthetic-secret", StringComparison.Ordinal));
    }
    [TestMethod]
    public async Task MissingOversizedAndMultipleTokensNeverCallProviderAndSecretsStayServerSide()
    {
        using var handler = new TurnstileHttpHandler("valid"); await using var app = Create(handler); await app.StartAsync();
        using var client = app.GetTestClient();
        using var missing = await client.PostAsync("/form", null); Assert.AreEqual(HttpStatusCode.BadRequest, missing.StatusCode);
        client.DefaultRequestHeaders.Add("X-Turnstile-Token", new string('x', 2049));
        using var oversized = await client.PostAsync("/form", null); Assert.AreEqual(HttpStatusCode.BadRequest, oversized.StatusCode);
        client.DefaultRequestHeaders.Remove("X-Turnstile-Token"); client.DefaultRequestHeaders.Add("X-Turnstile-Token", new[] { "one", "two" });
        using var repeated = await client.PostAsync("/form", null); Assert.AreEqual(HttpStatusCode.BadRequest, repeated.StatusCode);
        Assert.AreEqual(0, handler.Calls);
        using var config = await client.GetAsync("/configuration");
        var data = await config.Content.ReadFromJsonAsync<JsonElement>(); Assert.AreEqual(2, data.EnumerateObject().Count());
        Assert.AreEqual("synthetic-site-key", data.GetProperty("siteKey").GetString());
    }
    [TestMethod]
    public async Task SingleUseTokenCannotAuthorizeAnotherSubmission()
    {
        using var handler = new TurnstileHttpHandler("replay"); await using var app = Create(handler); await app.StartAsync();
        using var client = app.GetTestClient(); client.DefaultRequestHeaders.Add("X-Turnstile-Token", "synthetic-token");
        using var first = await client.PostAsync("/form", null); Assert.AreEqual(HttpStatusCode.NoContent, first.StatusCode);
        using var replay = await client.PostAsync("/form", null); Assert.AreEqual(HttpStatusCode.BadRequest, replay.StatusCode);
    }
    [TestMethod]
    public void ProductionCannotDisableProtectionOrStartWithoutKeys()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
        Assert.ThrowsExactly<InvalidOperationException>(() => builder.Services.AddHuzstudioTurnstile(builder.Configuration, builder.Environment));
        builder.Configuration["Turnstile:Enabled"] = "false";
        Assert.ThrowsExactly<InvalidOperationException>(() => builder.Services.AddHuzstudioTurnstile(builder.Configuration, builder.Environment));
    }
}

using Huzstudio.Platform.Hosting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Huzstudio.Platform.Api.Tests;

internal sealed class PlatformFixture(WebApplication app) : IAsyncDisposable
{
    internal WebApplication App { get; } = app;
    internal HttpClient Client { get; private set; } = null!;
    internal static PlatformFixture Create(IDictionary<string, string?>? overrides = null, string environment = "Testing", Action<IServiceCollection>? configure = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment });
        builder.WebHost.UseTestServer();
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Platform:ServiceName"] = "platform-tests",
            ["Platform:ServiceVersion"] = "0.1.0",
            ["ApiProtection:AllowedHosts:0"] = "localhost",
            ["ApiProtection:RequireHttps"] = "false"
        });
        if (overrides is not null) { builder.Configuration.AddInMemoryCollection(overrides); }
        builder.AddPlatformFoundation();
        configure?.Invoke(builder.Services);
        var app = builder.Build();
        app.UsePlatformFoundation();
        return new(app);
    }
    internal async Task StartAsync()
    {
        await App.StartAsync();
        Client = App.GetTestClient();
    }
    public async ValueTask DisposeAsync()
    {
        Client?.Dispose();
        await App.DisposeAsync();
    }
}

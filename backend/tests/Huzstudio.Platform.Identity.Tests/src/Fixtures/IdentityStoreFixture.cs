using Huzstudio.Platform.Identity.Hosting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.Platform.Identity.Tests;

internal sealed class IdentityStoreFixture<TUser, TContext> : IAsyncDisposable where TUser : IdentityUser where TContext : IdentityDbContext<TUser>
{
    private readonly WebApplication app;
    private readonly AsyncServiceScope scope;
    internal IServiceProvider Services => scope.ServiceProvider;
    internal IdentityStoreFixture(string variable)
    {
        string? connection = Environment.GetEnvironmentVariable(variable);
        if (connection is null) { Assert.Inconclusive("PostgreSQL integration requires the isolated identity verification script."); }
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Identity:RuntimeConnectionString"] = connection,
            ["Platform:ServiceName"] = "identity-storage-test",
            ["Platform:ServiceVersion"] = "0.1.0",
            ["ApiProtection:AllowedHosts:0"] = "localhost",
            ["ApiProtection:RequireHttps"] = "false"
        });
        builder.AddIdentityStorage<TUser, TContext>(false);
        app = builder.Build();
        scope = app.Services.CreateAsyncScope();
    }
    public async ValueTask DisposeAsync()
    {
        await scope.DisposeAsync();
        await app.DisposeAsync();
    }
}

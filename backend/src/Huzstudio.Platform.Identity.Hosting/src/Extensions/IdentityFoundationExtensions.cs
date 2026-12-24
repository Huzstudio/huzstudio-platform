using Huzstudio.Platform.Hosting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Huzstudio.Platform.Identity.Hosting;

/// <summary>Registers storage only; deliberately does not open login or protocol endpoints.</summary>
public static class IdentityFoundationExtensions
{
    public static WebApplicationBuilder AddIdentityStorage<TUser, TContext>(this WebApplicationBuilder builder, bool migrationMode)
        where TUser : IdentityUser
        where TContext : IdentityDbContext<TUser>
    {
        string key = migrationMode ? "Identity:MigrationConnectionString" : "Identity:RuntimeConnectionString";
        string connection = IdentityConnectionPolicy.Validate(builder.Configuration[key], builder.Environment.IsDevelopment());
        builder.AddPlatformFoundation();
        // SQL/driver diagnostics can include statement text or values. No SQL logs in this foundation.
        builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.None);
        builder.Logging.AddFilter("Npgsql", LogLevel.None);
        builder.Services.AddDbContext<TContext>(options => options
            .UseNpgsql(connection, postgres => postgres.CommandTimeout(5)).UseOpenIddict());
        if (!migrationMode) { builder.AddDatabaseOperationalTelemetry(provider => provider.GetRequiredService<TContext>().Database.GetDbConnection()); }
        builder.Services.AddIdentityCore<TUser>(options =>
        {
            options.SignIn.RequireConfirmedEmail = true;
            options.User.RequireUniqueEmail = true;
        }).AddRoles<IdentityRole>().AddEntityFrameworkStores<TContext>();
        builder.Services.AddOpenIddict().AddCore(options => options.UseEntityFrameworkCore().UseDbContext<TContext>());
        builder.Services.AddHealthChecks().AddCheck<IdentityDatabaseHealthCheck<TContext>>("identity_database", tags: ["ready"]);
        return builder;
    }

    public static async Task<int> RunIdentityHostAsync<TUser, TContext>(string[] args, Action<WebApplicationBuilder>? configure = null, Action<WebApplication>? map = null, Action<WebApplication>? beforePipeline = null, Func<WebApplication, string[], Task<int?>>? command = null)
        where TUser : IdentityUser
        where TContext : IdentityDbContext<TUser>
    {
        bool migration = args is ["--migrate"];
        if (args.Length != 0 && !migration && command is null)
        {
            throw new ArgumentException("Only the explicit migration mode is supported.");
        }
        var builder = WebApplication.CreateBuilder();
        builder.AddIdentityStorage<TUser, TContext>(migration);
        if (!migration) { configure?.Invoke(builder); }
        await using var app = builder.Build();
        if (migration)
        {
            await using var scope = app.Services.CreateAsyncScope();
            using CancellationTokenSource deadline = new(TimeSpan.FromSeconds(30));
            await scope.ServiceProvider.GetRequiredService<TContext>().Database.MigrateAsync(deadline.Token);
            Console.WriteLine("Identity database migrations applied.");
            return 0;
        }
        if (!migration && args.Length > 0)
        {
            int? result = command is null ? null : await command(app, args);
            if (result is not null) { return result.Value; }
            throw new ArgumentException("Unsupported explicit identity command.");
        }
        beforePipeline?.Invoke(app);
        app.UsePlatformFoundation();
        map?.Invoke(app);
        await app.RunAsync();
        return 0;
    }
}

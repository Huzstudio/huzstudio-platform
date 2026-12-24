using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Huzstudio.AspNetCore;
using Huzstudio.Observability;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Huzstudio.Platform.Hosting;

/// <summary>Composes technical host services; contains no business endpoints.</summary>
public static class PlatformExtensions
{
    public static WebApplicationBuilder AddPlatformFoundation(this WebApplicationBuilder builder)
    {
        PlatformOptions identity = builder.Configuration.GetRequiredSection("Platform").Get<PlatformOptions>()
            ?? throw new InvalidOperationException("Platform configuration is required.");
        ApiProtectionOptions protection = builder.Configuration.GetRequiredSection("ApiProtection").Get<ApiProtectionOptions>()
            ?? throw new InvalidOperationException("API protection configuration is required.");
        builder.Logging.ClearProviders();
        builder.Logging.AddJsonConsole(options => options.IncludeScopes = false);
        builder.AddOperationalTelemetry(identity.ServiceName, identity.ServiceVersion);
        builder.Services.AddHuzstudioApi();
        builder.AddHuzstudioApiProtection(protection);
        builder.AddHuzstudioObservability(identity.ServiceName, identity.ServiceVersion, "host.started", "host.stopping");
        builder.Services.Configure<HostOptions>(options => options.ShutdownTimeout = TimeSpan.FromSeconds(10));
        builder.Services.AddHealthChecks().AddCheck<ReadinessHealthCheck>("lifecycle", tags: ["ready"]);
        builder.Services.AddSingleton<HealthProbeGate>();
        builder.Services.AddHostedService<LifecycleTelemetry>();
        return builder;
    }

    public static WebApplication UsePlatformFoundation(this WebApplication app)
    {
        app.UseHuzstudioApi();
        app.UseHuzstudioApiProtection();
        app.MapWhen(context => context.Request.Path.Equals("/health/live", StringComparison.OrdinalIgnoreCase) ||
            context.Request.Path.Equals("/health/ready", StringComparison.OrdinalIgnoreCase), health =>
        {
            health.UseMiddleware<HealthProbeMiddleware>();
            health.Run(async context =>
            {
                if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method))
                {
                    context.Response.Headers.Allow = "GET, HEAD";
                    context.Response.StatusCode = StatusCodes.Status405MethodNotAllowed;
                    return;
                }
                bool ready = context.Request.Path.Equals("/health/ready", StringComparison.OrdinalIgnoreCase);
                HealthReport report = await context.RequestServices.GetRequiredService<HealthCheckService>()
                    .CheckHealthAsync(registration => ready && registration.Tags.Contains("ready"), context.RequestAborted);
                bool healthy = report.Status == HealthStatus.Healthy;
                context.Response.StatusCode = healthy ? 200 : 503;
                context.Response.Headers.CacheControl = "no-store";
                if (!HttpMethods.IsHead(context.Request.Method))
                {
                    await context.Response.WriteAsJsonAsync(new { status = healthy ? "healthy" : "unhealthy" }, context.RequestAborted);
                }
            });
        });
        app.UseRouting();
        app.UseOperationalTelemetry();
        app.UseHuzstudioApiLimits();
        return app;
    }
}

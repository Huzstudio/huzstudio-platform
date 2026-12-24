using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Huzstudio.AspNetCore;

/// <summary>Explicit host-level resource and ingress policies, independent of identity and business rules.</summary>
public static class ApiProtectionExtensions
{
    /// <summary>Name of the bounded, non-retrying outgoing HTTP client registered by this profile.</summary>
    public const string OutboundClientName = "Huzstudio.Api.Outbound";
    private const string CorsPolicyName = "Huzstudio.Api.Cors";

    /// <summary>Validates and snapshots a startup policy; no untrusted proxy is trusted by default.</summary>
    public static WebApplicationBuilder AddHuzstudioApiProtection(this WebApplicationBuilder builder, ApiProtectionOptions options)
    {
        ArgumentNullException.ThrowIfNull(builder);
        if (builder.Services.Any(descriptor => descriptor.ServiceType == typeof(ApiProtectionPolicy)))
        {
            throw new InvalidOperationException("API protection is already registered.");
        }
        ApiProtectionPolicy policy = new(options, builder.Environment);
        ApiProtectionOptions limits = policy.Options;
        builder.Services.AddSingleton(policy);
        builder.WebHost.ConfigureKestrel(server =>
        {
            server.AddServerHeader = false;
            server.AllowSynchronousIO = false;
            server.Limits.MaxRequestBodySize = limits.MaxRequestBodyBytes;
            server.Limits.MaxConcurrentConnections = limits.MaxConnections;
            server.Limits.MaxRequestHeadersTotalSize = 16 * 1024;
            server.Limits.MaxRequestHeaderCount = 64;
            server.Limits.MaxRequestLineSize = 4096;
            server.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(10);
            server.Limits.KeepAliveTimeout = TimeSpan.FromSeconds(30);
        });
        builder.Services.ConfigureHttpJsonOptions(json => json.SerializerOptions.MaxDepth = 32);
        builder.Services.Configure<ForwardedHeadersOptions>(forwarded =>
        {
            forwarded.ForwardedHeaders = limits.TrustedProxies.Count == 0 ? ForwardedHeaders.None
                : ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            forwarded.ForwardLimit = 1;
            forwarded.RequireHeaderSymmetry = true;
            forwarded.KnownProxies.Clear();
            forwarded.KnownIPNetworks.Clear();
            foreach (var address in limits.TrustedProxies)
            {
                forwarded.KnownProxies.Add(address);
                if (address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                {
                    forwarded.KnownProxies.Add(address.MapToIPv6());
                }
            }
        });
        builder.Services.AddCors(cors => cors.AddPolicy(CorsPolicyName, corsPolicy =>
        {
            corsPolicy.WithOrigins(limits.CorsOrigins.ToArray())
                .WithMethods("GET", "HEAD", "POST", "PUT", "PATCH", "DELETE", "OPTIONS")
                .WithHeaders("Content-Type", "Authorization", "If-Match")
                .WithExposedHeaders("X-Trace-Id", "Location", "Retry-After", "ETag");
        }));
        builder.Services.AddRateLimiter(rate =>
        {
            rate.GlobalLimiter = PartitionedRateLimiter.CreateChained(
                PartitionedRateLimiter.Create<HttpContext, string>(_ => RateLimitPartition.GetConcurrencyLimiter(
                    "instance", _ => new ConcurrencyLimiterOptions { PermitLimit = limits.MaxConcurrentRequests, QueueLimit = 0 })),
                PartitionedRateLimiter.Create<HttpContext, string>(_ => RateLimitPartition.GetFixedWindowLimiter(
                    "instance", _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = limits.RequestsPerMinute,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    })));
            rate.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            rate.OnRejected = (context, _) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retry))
                {
                    context.HttpContext.Response.Headers.RetryAfter =
                        Math.Max(1, (int)Math.Ceiling(retry.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
                }
                return ValueTask.CompletedTask;
            };
        });
        builder.Services.AddRequestTimeouts(timeouts => timeouts.DefaultPolicy = new RequestTimeoutPolicy
        {
            Timeout = limits.RequestTimeout,
            TimeoutStatusCode = StatusCodes.Status503ServiceUnavailable
        });
        builder.Services.AddHttpClient(OutboundClientName, client => client.Timeout = TimeSpan.FromSeconds(3))
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false,
                ConnectTimeout = TimeSpan.FromSeconds(1),
                PooledConnectionLifetime = TimeSpan.FromMinutes(5),
                MaxConnectionsPerServer = 16
            });
        builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);
        builder.Logging.AddFilter("System.Net.Http.HttpClient", LogLevel.Warning);
        builder.Logging.AddFilter("Huzstudio.Observability.OperationTelemetry", LogLevel.Warning);
        return builder;
    }

    /// <summary>Place after UseHuzstudioApi and before UseRouting; applies proxy and ingress policies.</summary>
    public static IApplicationBuilder UseHuzstudioApiProtection(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        app.ApplicationServices.GetRequiredService<ApiProtectionPolicy>();
        if (!app.Properties.ContainsKey(ApiPipelineState.ErrorBoundary) || app.Properties.ContainsKey(ApiPipelineState.Ingress))
        {
            throw new InvalidOperationException("Add the error boundary first, then ingress protection exactly once.");
        }
        app.Properties[ApiPipelineState.Ingress] = true;
        app.UseForwardedHeaders();
        return app.UseMiddleware<ApiIngressMiddleware>();
    }

    /// <summary>Place after UseRouting; enforces global no-queue quotas, cooperative deadlines and CORS.</summary>
    public static IApplicationBuilder UseHuzstudioApiLimits(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        app.ApplicationServices.GetRequiredService<ApiProtectionPolicy>();
        if (!app.Properties.ContainsKey(ApiPipelineState.Ingress) || app.Properties.ContainsKey(ApiPipelineState.Limits))
        {
            throw new InvalidOperationException("Add ingress protection first, then API limits exactly once.");
        }
        app.Properties[ApiPipelineState.Limits] = true;
        app.UseRateLimiter();
        app.UseRequestTimeouts();
        return app.UseCors(CorsPolicyName);
    }
}

using System.Net;

namespace Huzstudio.AspNetCore;

/// <summary>Explicit, startup-only limits for a small JSON API; tune with measurements.</summary>
public sealed record ApiProtectionOptions
{
    /// <summary>Exact host names without schemes, ports, or wildcards. At least one is required.</summary>
    public IReadOnlyList<string> AllowedHosts { get; init; } = [];
    /// <summary>Exact proxy socket addresses trusted for one forwarded for/proto hop.</summary>
    public IReadOnlyList<IPAddress> TrustedProxies { get; init; } = [];
    /// <summary>Explicit browser origins. Empty means no cross-origin permission; credentials stay disabled.</summary>
    public IReadOnlyList<string> CorsOrigins { get; init; } = [];
    /// <summary>Reject cleartext HTTP; disabling is allowed only in Development or Testing.</summary>
    public bool RequireHttps { get; init; } = true;
    /// <summary>Maximum request body, including unknown-length bodies; default 1 MiB.</summary>
    public long MaxRequestBodyBytes { get; init; } = 1024 * 1024;
    /// <summary>Maximum active requests per instance, with no queue.</summary>
    public int MaxConcurrentRequests { get; init; } = 64;
    /// <summary>Fixed-window request quota per instance, with no queue.</summary>
    public int RequestsPerMinute { get; init; } = 300;
    /// <summary>Cooperative request deadline; handlers must propagate RequestAborted.</summary>
    public TimeSpan RequestTimeout { get; init; } = TimeSpan.FromSeconds(10);
    /// <summary>Maximum Kestrel TCP connections; HTTP/2 streams also pass through the request limiter.</summary>
    public int MaxConnections { get; init; } = 128;
}

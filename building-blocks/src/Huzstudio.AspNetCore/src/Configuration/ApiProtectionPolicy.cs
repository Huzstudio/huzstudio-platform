using System.Collections.Frozen;
using Microsoft.Extensions.Hosting;

namespace Huzstudio.AspNetCore;

internal sealed class ApiProtectionPolicy
{
    internal ApiProtectionOptions Options { get; }
    internal FrozenSet<string> Hosts { get; }

    internal ApiProtectionPolicy(ApiProtectionOptions options, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(options.AllowedHosts);
        ArgumentNullException.ThrowIfNull(options.TrustedProxies);
        ArgumentNullException.ThrowIfNull(options.CorsOrigins);
        if (options.AllowedHosts.Count is < 1 or > 32 || options.AllowedHosts.Any(host =>
            string.IsNullOrWhiteSpace(host) || Uri.CheckHostName(host) is not (UriHostNameType.Dns or UriHostNameType.IPv4) ||
            host.Contains('*') || host.Contains(':')))
        {
            throw new ArgumentException("Configure 1–32 exact DNS host names or IPv4 addresses.");
        }
        if (options.TrustedProxies.Count > 16 || options.TrustedProxies.Any(address => address is null))
        {
            throw new ArgumentException("Configure at most 16 explicit proxy addresses.");
        }
        if (options.CorsOrigins.Count > 16 || options.CorsOrigins.Any(origin =>
            origin.Contains('*') || !Uri.TryCreate(origin, UriKind.Absolute, out Uri? uri) ||
            (uri.Scheme != "https" && uri.Scheme != "http") ||
            uri.AbsolutePath != "/" || uri.Query.Length != 0 || uri.Fragment.Length != 0 ||
            uri.UserInfo.Length != 0 || origin.EndsWith('/') ||
            (!environment.IsDevelopment() && environment.EnvironmentName != "Testing" && uri.Scheme != "https")))
        {
            throw new ArgumentException("Configure explicit origins without paths, credentials, or trailing slashes.");
        }
        if (!options.RequireHttps && !environment.IsDevelopment() && environment.EnvironmentName != "Testing")
        {
            throw new ArgumentException("HTTPS is required outside Development and Testing.");
        }
        if (options.MaxRequestBodyBytes is < 1 or > 16 * 1024 * 1024 ||
            options.MaxConcurrentRequests is < 1 or > 1024 || options.RequestsPerMinute is < 1 or > 100_000 ||
            options.MaxConnections is < 1 or > 4096 ||
            options.RequestTimeout < TimeSpan.FromMilliseconds(50) || options.RequestTimeout > TimeSpan.FromMinutes(1))
        {
            throw new ArgumentException("API limits must be positive and within the supported JSON profile bounds.");
        }
        Options = options with
        {
            AllowedHosts = Array.AsReadOnly(options.AllowedHosts.ToArray()),
            TrustedProxies = Array.AsReadOnly(options.TrustedProxies.Select(address => System.Net.IPAddress.Parse(address.ToString())).ToArray()),
            CorsOrigins = Array.AsReadOnly(options.CorsOrigins.ToArray())
        };
        Hosts = Options.AllowedHosts.ToFrozenSet(StringComparer.OrdinalIgnoreCase);
    }
}

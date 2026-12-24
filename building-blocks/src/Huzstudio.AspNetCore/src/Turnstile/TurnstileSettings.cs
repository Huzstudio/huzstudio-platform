using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Huzstudio.AspNetCore;

internal sealed class TurnstileSettings
{
    internal bool Enabled { get; }
    internal string SiteKey { get; }
    internal string Secret { get; }
    internal string[] Hostnames { get; }
    internal TurnstileSettings(IConfiguration configuration, IHostEnvironment environment)
    {
        Enabled = configuration.GetValue<bool?>("Turnstile:Enabled") ?? !environment.IsDevelopment();
        SiteKey = configuration["Turnstile:SiteKey"] ?? "";
        Secret = configuration["Turnstile:SecretKey"] ?? "";
        Hostnames = configuration.GetSection("Turnstile:AllowedHostnames").Get<string[]>() ?? [];
        if (!Enabled && !environment.IsDevelopment()) { throw new InvalidOperationException("Turnstile cannot be disabled outside Development."); }
        if (Enabled && (string.IsNullOrWhiteSpace(SiteKey) || SiteKey.Length > 256 || string.IsNullOrWhiteSpace(Secret) || Secret.Length > 256 || Hostnames.Length is < 1 or > 20 || Hostnames.Any(value => Uri.CheckHostName(value) == UriHostNameType.Unknown || value != value.ToLowerInvariant())))
        { throw new InvalidOperationException("Turnstile requires keys and explicit lowercase allowed hostnames."); }
    }
}

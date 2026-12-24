using System.Net;

namespace Huzstudio.Platform.Identity.PublicApi;

internal sealed record LocationServiceOptions(Uri BaseAddress)
{
    internal static LocationServiceOptions Create(IConfiguration configuration, IHostEnvironment environment)
    {
        string? configured = configuration["Locations:BaseAddress"];
        if (string.IsNullOrWhiteSpace(configured))
        {
            if (!environment.IsDevelopment()) { throw new InvalidOperationException("A secure location catalog endpoint is required."); }
            configured = "http://127.0.0.1:5302/";
        }
        if (!Uri.TryCreate(configured, UriKind.Absolute, out var address) || address.UserInfo.Length != 0
            || address.Query.Length != 0 || address.Fragment.Length != 0 || address.AbsolutePath != "/"
            || environment.IsDevelopment() && address.Scheme == Uri.UriSchemeHttp && !address.IsLoopback
            || !environment.IsDevelopment() && address.Scheme != Uri.UriSchemeHttps
            || address.Scheme != Uri.UriSchemeHttp && address.Scheme != Uri.UriSchemeHttps)
        { throw new InvalidOperationException("The location catalog endpoint must be a trusted HTTPS origin."); }
        return new(address);
    }
}

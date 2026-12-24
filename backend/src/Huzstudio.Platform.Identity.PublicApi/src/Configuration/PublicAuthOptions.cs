namespace Huzstudio.Platform.Identity.PublicApi;

internal sealed record PublicAuthOptions(Uri Issuer)
{
    internal static PublicAuthOptions Create(IConfiguration configuration, bool development)
    {
        if (!Uri.TryCreate(configuration["PublicAuth:Issuer"], UriKind.Absolute, out var issuer)
            || !string.IsNullOrEmpty(issuer.Query) || !string.IsNullOrEmpty(issuer.Fragment) || issuer.AbsolutePath != "/"
            || issuer.UserInfo.Length != 0 || issuer.Scheme != "https" && !(development && issuer.IsLoopback && issuer.Scheme == "http"))
        { throw new InvalidOperationException("An explicit trusted public identity issuer is required."); }
        return new(issuer);
    }
}

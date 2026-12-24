namespace Huzstudio.Platform.Identity.PublicApi;

internal sealed class PublicFrontendLinks(Uri? origin)
{
    internal static PublicFrontendLinks Create(IConfiguration configuration, bool development)
    {
        string? value = configuration["PublicAuth:FrontendOrigin"];
        if (string.IsNullOrWhiteSpace(value)) { return new(null); }
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || uri.UserInfo.Length != 0
            || uri.AbsolutePath != "/" || uri.Query.Length != 0 || uri.Fragment.Length != 0
            || uri.Scheme != "https" && !(development && uri.IsLoopback && uri.Scheme == "http"))
        { throw new InvalidOperationException("A trusted HTTPS public auth frontend origin is required."); }
        return new(uri);
    }

    internal string? For(ConfirmationMessage message)
    {
        if (origin is null) { return null; }
        string path = message.Purpose switch
        {
            "confirmation" => "verify-email",
            "password-reset" => "reset-password",
            "email-change" => "verify-email-change",
            _ => throw new InvalidOperationException("Unsupported public email purpose.")
        };
        return new Uri(origin, path).AbsoluteUri + "#userId=" + Uri.EscapeDataString(message.UserId)
            + "&token=" + Uri.EscapeDataString(message.Token);
    }
}

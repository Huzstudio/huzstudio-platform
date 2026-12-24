using System.Text.Encodings.Web;

namespace Huzstudio.Platform.Identity.PublicApi;

internal static class AuthEmailTemplate
{
    private static readonly string Markup = Load();

    internal static string Render(AuthEmailContent content, string actionUrl)
    {
        if (!Uri.TryCreate(actionUrl, UriKind.Absolute, out var uri) || uri.UserInfo.Length != 0
            || uri.Scheme != "https" && !(uri.IsLoopback && uri.Scheme == "http"))
        { throw new ArgumentException("A trusted auth action URL is required.", nameof(actionUrl)); }
        var encoder = HtmlEncoder.Default;
        return Markup.Replace("{{title}}", encoder.Encode(content.Title), StringComparison.Ordinal)
            .Replace("{{description}}", string.Join("<br />", content.Description.Split('\n').Select(encoder.Encode)), StringComparison.Ordinal)
            .Replace("{{actionLabel}}", encoder.Encode(content.ActionLabel), StringComparison.Ordinal)
            .Replace("{{footer}}", encoder.Encode(content.Footer), StringComparison.Ordinal)
            .Replace("{{actionUrl}}", encoder.Encode(actionUrl), StringComparison.Ordinal);
    }

    private static string Load()
    {
        using var stream = typeof(AuthEmailTemplate).Assembly.GetManifestResourceStream("Huzstudio.AuthAction.html")
            ?? throw new InvalidOperationException("The auth email template is missing.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}

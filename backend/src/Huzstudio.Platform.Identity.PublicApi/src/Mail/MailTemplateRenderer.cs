namespace Huzstudio.Platform.Identity.PublicApi;

/// <summary>Plain-text placeholder substitution; no expressions, loops or HTML are interpreted.</summary>
internal static class MailTemplateRenderer
{
    internal static readonly string[] Placeholders = ["{{ad}}", "{{soyad}}", "{{eposta}}"];
    internal static string Render(string text, string firstName, string lastName, string email) => text
        .Replace("{{ad}}", firstName.Length > 0 ? firstName : "Merhaba", StringComparison.Ordinal)
        .Replace("{{soyad}}", lastName, StringComparison.Ordinal)
        .Replace("{{eposta}}", email, StringComparison.Ordinal);
}

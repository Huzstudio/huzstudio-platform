using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;

namespace Huzstudio.Platform.Identity.Hosting;

public sealed record ResendEmailOptions(string ApiKey, string FromEmail, string FromName)
{
    public override string ToString() => nameof(ResendEmailOptions);
    public static ResendEmailOptions Create(IConfiguration configuration)
    {
        string? key = configuration["RESEND_API_KEY"], from = configuration["RESEND_FROM_EMAIL"];
        string name = configuration["RESEND_FROM_NAME"] ?? "Huzstudio";
        if (string.IsNullOrWhiteSpace(key) || key.Any(char.IsWhiteSpace) || key.Length > 512 || from is null || from.Length > 254
            || from.Any(char.IsControl) || !new EmailAddressAttribute().IsValid(from) || string.IsNullOrWhiteSpace(name) || name.Length > 100
            || name.Any(character => char.IsControl(character) || character is '<' or '>'))
        { throw new InvalidOperationException("Explicit Resend credentials and sender configuration are required."); }
        return new(key, from, name);
    }
}

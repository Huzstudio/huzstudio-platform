using System.ComponentModel.DataAnnotations;

namespace Huzstudio.Platform.Identity.PublicApi;

internal static class RegistrationInput
{
    internal static bool Email(string? email) => !string.IsNullOrWhiteSpace(email) && email.Trim().Length <= 254 &&
        !email.Any(char.IsControl) && new EmailAddressAttribute().IsValid(email.Trim());
    internal static bool Password(string? password) => !string.IsNullOrWhiteSpace(password) &&
        password.Length is >= RegistrationPolicy.MinimumPasswordLength and <= RegistrationPolicy.MaximumPasswordLength;
    internal static bool Confirmation(ConfirmEmailRequest request) => request.UserId is { Length: <= 36 } &&
        Guid.TryParse(request.UserId, out _) && request.Token is { Length: > 0 and <= 4096 } && Password(request.Password);
}

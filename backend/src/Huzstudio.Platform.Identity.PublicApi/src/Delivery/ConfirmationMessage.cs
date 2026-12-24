namespace Huzstudio.Platform.Identity.PublicApi;

/// <summary>Sensitive delivery payload, never an HTTP result or log state.</summary>
public sealed record ConfirmationMessage(string Email, string UserId, string Token, DateTimeOffset ExpiresAt, string Purpose = "confirmation", string? ActionUrl = null)
{
    public override string ToString() => nameof(ConfirmationMessage);
}

namespace Huzstudio.Platform.Identity.PublicApi;

/// <summary>Explicit commercial e-mail consent. Absence means no consent; operational mail is unaffected.</summary>
public sealed class MailPreference
{
    public string UserId { get; set; } = "";
    public bool MarketingOptIn { get; set; }
    public string Source { get; set; } = "account";
    public DateTimeOffset UpdatedAt { get; set; }
}

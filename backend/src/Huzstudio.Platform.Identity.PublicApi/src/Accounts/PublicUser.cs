using Microsoft.AspNetCore.Identity;

namespace Huzstudio.Platform.Identity.PublicApi;

/// <summary>Independent public credential record; never shared with the admin identity area.</summary>
public sealed class PublicUser : IdentityUser
{
    public DateTimeOffset? FrozenAt { get; set; }
    public DateTimeOffset? DeletionRequestedAt { get; set; }
    public DateTimeOffset? DeletionScheduledAt { get; set; }
    public bool Disabled { get; set; }
    public string? ConfirmationTokenHash { get; set; }
    public DateTimeOffset? ConfirmationExpiresAt { get; set; }
    public DateTimeOffset? ConfirmationLastSentAt { get; set; }
}

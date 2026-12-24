namespace Huzstudio.Platform.Identity.PublicApi;

public sealed record PublicDirectoryEntry(string Id, string? Email, string FirstName, string LastName, bool EmailConfirmed, bool Disabled,
    DateTimeOffset? FrozenAt = null, DateTimeOffset? DeletionScheduledAt = null, bool? TwoFactorEnabled = null, long? CountryId = null)
{
    public override string ToString() => nameof(PublicDirectoryEntry);
}

namespace Huzstudio.Platform.Api;

public sealed record PlatformFeatureFlagRequest(string? Key, string? Description, bool? Enabled, string[]? Products, string[]? Organizations, int? Percentage)
{
    internal bool Valid(bool create) => (!create || Key is { Length: >= 2 and <= 64 } && Key[0] is >= 'a' and <= 'z' && Key.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '-' or '.'))
        && Description is { Length: <= 250 } && !Description.Any(char.IsControl) && Enabled is not null && Percentage is >= 0 and <= 100
        && Products is { Length: <= 16 } && Products.All(OrganizationManagementService.ProductId)
        && Organizations is { Length: <= 200 } && Organizations.All(id => Guid.TryParseExact(id, "D", out _));
    public override string ToString() => nameof(PlatformFeatureFlagRequest);
}

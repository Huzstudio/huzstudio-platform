namespace Huzstudio.Platform.Api;

public sealed record PlatformAnnouncementRequest(string? Product, string? Severity, string? Message, DateTimeOffset? StartsAt, DateTimeOffset? EndsAt)
{
    internal bool Valid => Product is { Length: >= 2 and <= 64 } && (Product == "all" || OrganizationManagementService.ProductId(Product)) && Severity is "info" or "warning" or "critical"
        && Message is { Length: >= 5 and <= 500 } && !Message.Any(char.IsControl) && StartsAt is not null && EndsAt is not null && EndsAt > StartsAt && EndsAt - StartsAt <= TimeSpan.FromDays(31);
    public override string ToString() => nameof(PlatformAnnouncementRequest);
}

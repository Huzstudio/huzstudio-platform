namespace Huzstudio.Platform.Api;

public sealed record OrganizationRequest(string? Name, string? OwnerUserId)
{
    public override string ToString() => nameof(OrganizationRequest);
}

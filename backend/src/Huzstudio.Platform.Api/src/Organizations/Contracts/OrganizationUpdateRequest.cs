namespace Huzstudio.Platform.Api;

public sealed record OrganizationUpdateRequest(string? Name, bool? Disabled)
{
    public override string ToString() => nameof(OrganizationUpdateRequest);
}

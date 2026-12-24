namespace Huzstudio.Platform.Api;

internal sealed class DineOrganizationResponse
{
    public Guid OrganizationId { get; init; }
    public string Name { get; init; } = "";
    public string Role { get; init; } = "";
    public bool CanRead { get; init; }
    public bool CanWrite { get; init; }
}

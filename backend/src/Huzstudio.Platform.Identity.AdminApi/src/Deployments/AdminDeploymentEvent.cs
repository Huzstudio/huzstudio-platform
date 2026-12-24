namespace Huzstudio.Platform.Identity.AdminApi;

public sealed record AdminDeploymentEvent(Guid? Id, string? Service, string? Revision, string? Environment, string? Status, string? Actor, string? Detail)
{
    public override string ToString() => nameof(AdminDeploymentEvent);
}

namespace Huzstudio.Platform.Identity.AdminApi;

public sealed record UpdateAdministratorStatusRequest(bool? Disabled)
{
    public override string ToString() => nameof(UpdateAdministratorStatusRequest);
}

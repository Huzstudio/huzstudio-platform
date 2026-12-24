namespace Huzstudio.Platform.Identity.AdminApi;

public sealed record AdminMeResponse(AdministratorSummary Administrator, string[] Permissions, Guid SessionId)
{
    public override string ToString() => nameof(AdminMeResponse);
}

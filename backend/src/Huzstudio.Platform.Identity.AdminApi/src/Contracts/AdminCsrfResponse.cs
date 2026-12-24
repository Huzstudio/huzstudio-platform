namespace Huzstudio.Platform.Identity.AdminApi;

public sealed record AdminCsrfResponse(string? Token)
{
    public override string ToString() => nameof(AdminCsrfResponse);
}

namespace Huzstudio.Platform.Identity.AdminApi;

public sealed record AdminPasswordChangeRequest(string? CurrentPassword, string? NewPassword)
{
    public override string ToString() => nameof(AdminPasswordChangeRequest);
}

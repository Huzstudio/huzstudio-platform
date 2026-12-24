namespace Huzstudio.Platform.Identity.AdminApi;

public sealed class AdminUserPreference
{
    public string UserId { get; set; } = "";
    public string Key { get; set; } = "";
    public string Value { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
}

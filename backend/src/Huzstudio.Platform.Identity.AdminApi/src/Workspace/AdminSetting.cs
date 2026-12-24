namespace Huzstudio.Platform.Identity.AdminApi;

public sealed class AdminSetting
{
    public string Key { get; set; } = "";
    public string Value { get; set; } = "{}";
    public string UpdatedBy { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
}

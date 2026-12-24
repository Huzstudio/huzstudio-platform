namespace Huzstudio.Platform.Identity.AdminApi;

public sealed class AdminAlertState
{
    public string Key { get; set; } = "";
    public string State { get; set; } = "inactive";
    public DateTimeOffset ChangedAt { get; set; }
    public DateTimeOffset? NotifiedAt { get; set; }
}

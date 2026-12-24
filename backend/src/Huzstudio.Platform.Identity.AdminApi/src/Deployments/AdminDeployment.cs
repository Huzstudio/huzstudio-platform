namespace Huzstudio.Platform.Identity.AdminApi;

public sealed class AdminDeployment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Service { get; set; } = "";
    public string Revision { get; set; } = "";
    public string Environment { get; set; } = "";
    public string Status { get; set; } = "started";
    public string? Actor { get; set; }
    public string? Detail { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
}

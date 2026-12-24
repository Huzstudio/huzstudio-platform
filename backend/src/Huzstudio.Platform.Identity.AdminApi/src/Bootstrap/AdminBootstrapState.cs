namespace Huzstudio.Platform.Identity.AdminApi;

public sealed class AdminBootstrapState
{
    public int Id { get; set; } = 1;
    public string RootUserId { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

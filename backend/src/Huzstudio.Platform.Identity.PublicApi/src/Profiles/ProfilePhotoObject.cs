namespace Huzstudio.Platform.Identity.PublicApi;

public sealed class ProfilePhotoObject
{
    public string Key { get; set; } = "";
    public bool PendingDelete { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

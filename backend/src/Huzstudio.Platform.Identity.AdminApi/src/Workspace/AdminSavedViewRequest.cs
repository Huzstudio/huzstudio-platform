namespace Huzstudio.Platform.Identity.AdminApi;

public sealed record AdminSavedViewRequest(string? Screen, string? Name, string? Query)
{
    public override string ToString() => nameof(AdminSavedViewRequest);
}

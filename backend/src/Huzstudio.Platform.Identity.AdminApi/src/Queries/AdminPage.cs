namespace Huzstudio.Platform.Identity.AdminApi;

public sealed record AdminPage<T>(IReadOnlyList<T> Items, string? NextCursor);

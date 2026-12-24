namespace Huzstudio.Platform.Api;

internal sealed record DineOrganizationPage(IReadOnlyList<DineOrganizationResponse> Items, string? NextCursor);

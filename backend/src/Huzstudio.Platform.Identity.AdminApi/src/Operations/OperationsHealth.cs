namespace Huzstudio.Platform.Identity.AdminApi;

internal sealed record OperationsHealth(string Service, string Liveness, string Readiness, DateTimeOffset CheckedAt);

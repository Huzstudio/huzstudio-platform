namespace Huzstudio.Platform.Identity.AdminApi;

internal sealed record OperationsAlert(string Name, string Service, string State, string Severity, string Summary, double HoldSeconds, DateTimeOffset LastEvaluation, string Health, DateTimeOffset? ActiveAt);

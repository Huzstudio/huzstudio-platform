namespace Huzstudio.Platform.Identity.AdminApi;

public sealed record AdminCapability(string Id, string Name, string BackendState, string PanelState, string ManagementState, string[] ApiPaths);

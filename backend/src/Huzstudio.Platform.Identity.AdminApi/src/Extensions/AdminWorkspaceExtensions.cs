namespace Huzstudio.Platform.Identity.AdminApi;

internal static class AdminWorkspaceExtensions
{
    internal static void AddAdminWorkspace(this WebApplicationBuilder builder)
    {
        builder.AddDeploymentIngest();
        builder.Services.AddScoped<AdminDineClient>(); builder.Services.AddScoped<AdminNotifier>(); builder.Services.AddScoped<AdminApprovalService>();
        builder.Services.AddScoped<AdminSegmentResolver>(); builder.Services.AddScoped<AdminDunningService>(); builder.Services.AddScoped<AdminAlertDelivery>();
        builder.Services.AddHostedService<AdminAlertNotificationWorker>(); builder.Services.AddHostedService<AdminDunningWorker>();
    }
    internal static void MapAdminWorkspaceSurface(this WebApplication app)
    {
        app.MapAdminStepUp(); app.MapAdminApprovals(); app.MapAdminOperator(); app.MapAdminTickets(); app.MapAdminNotifications(); app.MapAdminWorkspace();
        app.MapAdminDeployments(); app.MapAdminMailExtensions(); app.MapAdminDunning(); app.MapAdminSearch(); app.MapAdminPlatformOverview(); app.MapPublicUserOverview();
        app.MapDineOperator(); app.MapPlatformControls();
    }
}

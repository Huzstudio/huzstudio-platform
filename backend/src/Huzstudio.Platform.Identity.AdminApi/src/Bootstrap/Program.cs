using Huzstudio.AspNetCore;
using Huzstudio.Platform.Identity.Hosting;
using Huzstudio.Platform.Identity.AdminApi;

return await IdentityFoundationExtensions.RunIdentityHostAsync<AdminUser, AdminIdentityDbContext>(args,
    builder => { builder.Services.AddHuzstudioTurnstile(builder.Configuration, builder.Environment); builder.AddAdminAuthentication(); builder.AddPublicDirectoryClient(); builder.AddDineManagement(); builder.AddOperationsQueries(); builder.AddAdminWorkspace(); builder.AddSiteVisits(); }, app => { app.MapAdminAuthentication(); app.MapAdminManagement(); app.MapAdminMfa(); app.MapPublicDirectoryClient(); app.MapPlatformManagement(); app.MapDineManagement(); app.MapDineSupport(); app.MapDineBillingAdministration(); app.MapLocationManagement(); app.MapAdminMail(); app.MapOperationsQueries(); app.MapAdminWorkspaceSurface(); app.MapSiteVisits(); app.MapStudio(); }, command: AdminBootstrapCommand.ExecuteAsync);

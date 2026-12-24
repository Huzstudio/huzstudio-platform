using Huzstudio.AspNetCore;
using Huzstudio.Platform.Identity.Hosting;
using Huzstudio.Platform.Identity.PublicApi;

return await IdentityFoundationExtensions.RunIdentityHostAsync<PublicUser, PublicIdentityDbContext>(args,
    builder => { builder.Services.AddHuzstudioTurnstile(builder.Configuration, builder.Environment); builder.AddPublicRegistration(); builder.AddPublicAuthentication(); },
    app => { app.UseMiddleware<PublicJsonRequestMiddleware>(); app.MapPublicRegistration(); app.MapPublicAccounts(); app.MapAccountLifecycle(); app.MapLanguagePreference(); app.MapPublicMfa(); app.MapPublicDirectory(); },
    app => app.UsePublicProtocol(), PublicClientProvisioning.ExecuteAsync);

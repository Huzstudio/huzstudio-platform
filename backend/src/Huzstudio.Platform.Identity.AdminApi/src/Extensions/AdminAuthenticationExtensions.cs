using Huzstudio.Platform.Identity.Hosting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;

namespace Huzstudio.Platform.Identity.AdminApi;

internal static class AdminAuthenticationExtensions
{
    internal static void AddAdminAuthentication(this WebApplicationBuilder builder)
    {
        var paths = IdentitySecretPaths.Create(builder.Configuration["AdminIdentity:Directory"]);
        foreach (string key in new[] { "IdentityKeys:Directory", "Registration:LocalDirectory" })
        {
            string? shared = builder.Configuration[key];
            if (!string.IsNullOrWhiteSpace(shared) && Path.GetFullPath(shared) == Directory.GetParent(paths.KeyDirectory)!.FullName)
            { throw new InvalidOperationException("Admin identity storage must be separate from public identity storage."); }
        }
        string mode = builder.Configuration["AdminDelivery:Mode"] ?? "Local";
        if (mode is not ("Local" or "Resend") || !builder.Environment.IsDevelopment() && mode != "Resend")
        { throw new InvalidOperationException("Admin production delivery/key protection must be configured explicitly."); }
        builder.Services.AddScoped<IdentityMfaVault<AdminUser>>();
        builder.Services.AddSingleton(paths); builder.Services.AddSingleton(TimeProvider.System);
        var protection = builder.Services.AddDataProtection().SetApplicationName(AdminSecurityPolicy.ApplicationName).PersistKeysToFileSystem(new DirectoryInfo(paths.KeyDirectory));
        if (!builder.Environment.IsDevelopment()) { protection.ProtectKeysWithCertificate(IdentityKeyCertificates.Load(builder.Configuration, "AdminIdentity:ProtectionCertificate")); }
        builder.Services.Configure<IdentityOptions>(identity =>
        {
            identity.Password.RequiredLength = AdminSecurityPolicy.MinimumPasswordLength; identity.Password.RequireDigit = false; identity.Password.RequireUppercase = false;
            identity.Password.RequireLowercase = false; identity.Password.RequireNonAlphanumeric = false; identity.Password.RequiredUniqueChars = 1;
            identity.Lockout.AllowedForNewUsers = true; identity.Lockout.MaxFailedAccessAttempts = 5; identity.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            identity.Tokens.ProviderMap[AdminSecurityPolicy.TokenProvider] = new TokenProviderDescriptor(typeof(DataProtectorTokenProvider<AdminUser>));
            identity.Tokens.PasswordResetTokenProvider = AdminSecurityPolicy.TokenProvider;
        });
        builder.Services.Configure<PasswordHasherOptions>(options => options.IterationCount = AdminSecurityPolicy.HashIterations);
        builder.Services.Configure<DataProtectionTokenProviderOptions>(options => { options.Name = "Huzstudio.Admin.Challenge.v1"; options.TokenLifespan = AdminSecurityPolicy.InvitationLifetime; });
        builder.Services.AddTransient<DataProtectorTokenProvider<AdminUser>>();
        builder.Services.AddAuthentication(options => { options.DefaultAuthenticateScheme = AdminSecurityPolicy.Scheme; options.DefaultChallengeScheme = AdminSecurityPolicy.Scheme; })
            .AddCookie(AdminSecurityPolicy.Scheme, cookie =>
            {
                cookie.Cookie.Name = builder.Environment.IsDevelopment() ? "Huzstudio.Admin.LocalSession" : "__Host-Huzstudio.Admin.Session";
                cookie.Cookie.HttpOnly = true; cookie.Cookie.SameSite = SameSiteMode.Strict; cookie.Cookie.Path = "/";
                cookie.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
                cookie.ExpireTimeSpan = AdminSecurityPolicy.SessionLifetime; cookie.SlidingExpiration = false; cookie.EventsType = typeof(AdminCookieEvents);
            });
        builder.Services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-Token"; options.Cookie.HttpOnly = true; options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.Name = builder.Environment.IsDevelopment() ? "Huzstudio.Admin.LocalCsrf" : "__Host-Huzstudio.Admin.Csrf";
            options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        });
        builder.Services.AddAuthorization(options =>
        {
            options.DefaultPolicy = new AuthorizationPolicyBuilder(AdminSecurityPolicy.Scheme).RequireAuthenticatedUser().Build();
            foreach (string permission in AdminPermissions.All)
            { options.AddPolicy(permission, policy => policy.AddAuthenticationSchemes(AdminSecurityPolicy.Scheme).RequireAuthenticatedUser().AddRequirements(new AdminPermissionRequirement(permission))); }
        });
        builder.Services.AddHttpContextAccessor(); builder.Services.AddScoped<IAuthorizationHandler, AdminPermissionHandler>();
        builder.Services.AddScoped<AdminCookieEvents>(); builder.Services.AddScoped<AdminSessionService>(); builder.Services.AddScoped<AdminChallengeService>();
        builder.Services.AddScoped<AdminManagementService>(); builder.Services.AddScoped<AdminQueryService>();
        builder.Services.AddSingleton<AdminCursorCodec>(); builder.Services.AddSingleton<AdminMessageProtection>();
        if (mode == "Local") { builder.Services.AddSingleton<IAdminMessageDelivery, LocalAdminMessageDelivery>(); }
        else { builder.Services.AddResendIdentityEmail(builder.Configuration); builder.Services.AddSingleton<IAdminMessageDelivery, ResendAdminMessageDelivery>(); }
        builder.Services.AddHostedService<AdminOutboxWorker>(); builder.Services.AddHostedService<AdminRetentionWorker>();
        if (builder.Environment.IsDevelopment()) { builder.Services.AddOpenApi(); }
        builder.Logging.AddFilter("Microsoft.AspNetCore.Authentication", LogLevel.None); builder.Logging.AddFilter("Microsoft.AspNetCore.Antiforgery", LogLevel.None);
        builder.Logging.AddFilter("OpenIddict", LogLevel.None);
    }
}

using Huzstudio.Platform.Hosting;
using Huzstudio.Platform.Identity.Hosting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Huzstudio.Platform.Media;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using OpenIddict.Abstractions;

namespace Huzstudio.Platform.Identity.PublicApi;

internal static class PublicAuthenticationExtensions
{
    internal static void AddPublicAuthentication(this WebApplicationBuilder builder)
    {
        builder.Services.AddScoped<IdentityMfaVault<PublicUser>>();
        builder.Services.AddPlatformMedia(builder.Configuration, builder.Environment.IsDevelopment());
        var options = PublicAuthOptions.Create(builder.Configuration, builder.Environment.IsDevelopment());
        builder.Services.AddSingleton(options);
        var local = builder.Services.Single(row => row.ServiceType == typeof(LocalConfirmationOptions)).ImplementationInstance as LocalConfirmationOptions
            ?? throw new InvalidOperationException("Public key storage must be configured first.");
        builder.Services.AddScoped<IPasswordHasher<PublicUser>, ImportedPublicPasswordHasher>();
        builder.Services.AddScoped<PublicSessionService>();
        builder.Services.AddScoped<PublicCookieEvents>();
        builder.Services.AddScoped<AccountRecoveryService>();
        builder.Services.AddScoped<PublicProfileService>();
        builder.Services.AddHostedService<ProfilePhotoCleanupWorker>();
        builder.Services.Configure<IdentityOptions>(identity =>
        {
            identity.Lockout.AllowedForNewUsers = true;
            identity.Lockout.MaxFailedAccessAttempts = 5;
            identity.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            identity.Tokens.PasswordResetTokenProvider = RegistrationPolicy.TokenProvider;
            identity.Tokens.ChangeEmailTokenProvider = RegistrationPolicy.TokenProvider;
        });
        builder.Services.AddAuthentication(authentication =>
        {
            authentication.DefaultAuthenticateScheme = PublicAuthPolicy.CookieScheme;
            authentication.DefaultChallengeScheme = PublicAuthPolicy.CookieScheme;
        }).AddCookie(PublicAuthPolicy.CookieScheme, cookie =>
        {
            cookie.Cookie.Name = builder.Environment.IsDevelopment() ? "Huzstudio.Public.LocalSession" : "__Host-Huzstudio.Public.Session";
            cookie.Cookie.HttpOnly = true; cookie.Cookie.SameSite = SameSiteMode.Lax;
            cookie.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
            cookie.Cookie.Path = "/"; cookie.ExpireTimeSpan = PublicAuthPolicy.SessionLifetime;
            cookie.SlidingExpiration = false; cookie.EventsType = typeof(PublicCookieEvents);
        });
        builder.Services.AddAntiforgery(antiforgery =>
        {
            antiforgery.HeaderName = "X-CSRF-Token";
            antiforgery.Cookie.Name = builder.Environment.IsDevelopment() ? "Huzstudio.Public.LocalCsrf" : "__Host-Huzstudio.Public.Csrf";
            antiforgery.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
            antiforgery.Cookie.HttpOnly = true; antiforgery.Cookie.SameSite = SameSiteMode.Strict;
        });
        builder.Services.AddAuthorization();
        if (builder.Environment.IsDevelopment()) { builder.Services.AddOpenApi(); }
        builder.Services.AddOpenIddict().AddCore(core => core.DisableEntityCaching()).AddServer(server =>
        {
            server.SetIssuer(options.Issuer).SetAuthorizationEndpointUris("/connect/authorize").SetTokenEndpointUris("/connect/token")
                .SetRevocationEndpointUris("/connect/revoke").SetIntrospectionEndpointUris("/connect/introspect");
            server.AllowAuthorizationCodeFlow().AllowRefreshTokenFlow().RequireProofKeyForCodeExchange();
            server.SetRefreshTokenReuseLeeway(TimeSpan.Zero).DisableSlidingRefreshTokenExpiration();
            server.SetAuthorizationCodeLifetime(TimeSpan.FromMinutes(1)).SetAccessTokenLifetime(TimeSpan.FromMinutes(5)).SetRefreshTokenLifetime(PublicAuthPolicy.RefreshLifetime);
            server.RegisterScopes(OpenIddictConstants.Scopes.Email, OpenIddictConstants.Scopes.Profile, "huzstudio.profile", "huzstudio.account", DineIdentityPolicy.Scope);
            server.AddEventHandler<OpenIddict.Server.OpenIddictServerEvents.ValidateIntrospectionRequestContext>(handler => handler
                .UseScopedHandler<DineIntrospectionHandler>()
                .SetOrder(OpenIddict.Server.OpenIddictServerHandlers.Introspection.ValidateAuthorizedParty.Descriptor.Order + 1));
            server.AddEventHandler<OpenIddict.Server.OpenIddictServerEvents.HandleIntrospectionRequestContext>(handler => handler
                .UseSingletonHandler<DineIntrospectionClaimsHandler>()
                .SetOrder(OpenIddict.Server.OpenIddictServerHandlers.Introspection.AttachApplicationClaims.Descriptor.Order + 1));
            var signing = builder.Environment.IsDevelopment() ? DevelopmentIdentityCertificates.Load(local.KeyDirectory, "public-signing")
                : IdentityKeyCertificates.Load(builder.Configuration, "PublicAuth:SigningCertificate");
            var encryption = builder.Environment.IsDevelopment() ? DevelopmentIdentityCertificates.Load(local.KeyDirectory, "public-encryption")
                : IdentityKeyCertificates.Load(builder.Configuration, "PublicAuth:EncryptionCertificate");
            if (signing.Thumbprint == encryption.Thumbprint) { throw new InvalidOperationException("Distinct signing and encryption certificates are required."); }
            server.AddSigningCertificate(signing); server.AddEncryptionCertificate(encryption);
            var integration = server.UseAspNetCore().EnableAuthorizationEndpointPassthrough().EnableTokenEndpointPassthrough();
            if (builder.Environment.IsDevelopment() && options.Issuer.Scheme == "http") { integration.DisableTransportSecurityRequirement(); }
        }).AddValidation(validation =>
        {
            validation.UseLocalServer(); validation.UseAspNetCore(); validation.EnableTokenEntryValidation(); validation.EnableAuthorizationEntryValidation();
            validation.AddAudiences(PublicAuthPolicy.Audience, DineIdentityPolicy.Audience);
        });
        builder.Logging.AddFilter("OpenIddict", LogLevel.None);
        builder.Logging.AddFilter("Microsoft.AspNetCore.Antiforgery", LogLevel.None);
        builder.Logging.AddFilter("Microsoft.AspNetCore.Authentication", LogLevel.None);
    }

    internal static void UsePublicProtocol(this WebApplication app)
    {
        app.MapWhen(context => IsProtocol(context.Request.Path), branch =>
        {
            branch.UseForwardedHeaders();
            branch.UseMiddleware<PublicProtocolMiddleware>();
            branch.UseRouting(); branch.UseOperationalTelemetry(); branch.UseRateLimiter(); branch.UseRequestTimeouts();
            branch.UseAuthentication();
            branch.Run(async context =>
            {
                IResult result = context.Request.Path == "/connect/authorize" ? await PublicProtocolEndpoints.AuthorizeAsync(context)
                    : context.Request.Path == "/connect/token" ? await PublicProtocolEndpoints.ExchangeAsync(context)
                    : Results.NotFound();
                await result.ExecuteAsync(context);
            });
        });
    }
    internal static bool IsProtocol(PathString path) => path.StartsWithSegments("/connect") || path.StartsWithSegments("/.well-known");
}

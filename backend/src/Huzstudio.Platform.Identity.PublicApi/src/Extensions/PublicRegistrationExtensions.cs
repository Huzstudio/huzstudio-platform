using Huzstudio.Platform.Identity.Hosting;
using Huzstudio.AspNetCore;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using System.Net;

namespace Huzstudio.Platform.Identity.PublicApi;

public static class PublicRegistrationExtensions
{
    public static void AddPublicRegistration(this WebApplicationBuilder builder)
    {
        builder.Services.AddSingleton(PublicFrontendLinks.Create(builder.Configuration, builder.Environment.IsDevelopment()));
        LocationServiceOptions locationOptions = LocationServiceOptions.Create(builder.Configuration, builder.Environment);
        builder.Services.AddSingleton(locationOptions);
        builder.Services.AddHttpClient<PlatformLocationSelectionValidator>((services, client) =>
        {
            client.BaseAddress = services.GetRequiredService<LocationServiceOptions>().BaseAddress;
            client.Timeout = TimeSpan.FromSeconds(3);
        }).ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            ConnectTimeout = TimeSpan.FromSeconds(1),
            MaxConnectionsPerServer = 16
        });
        string mode = builder.Configuration["Delivery:Mode"] ?? "Local";
        if (mode is not ("Local" or "Resend") || !builder.Environment.IsDevelopment() && mode != "Resend")
        { throw new InvalidOperationException("An explicit production delivery and key policy is required."); }
        LocalConfirmationOptions local = LocalConfirmationOptions.Create(builder.Configuration["IdentityKeys:Directory"] ?? builder.Configuration["Registration:LocalDirectory"]);
        builder.Services.AddSingleton(local);
        builder.Services.AddSingleton(TimeProvider.System);
        var protection = builder.Services.AddDataProtection().SetApplicationName(RegistrationPolicy.ApplicationName)
            .PersistKeysToFileSystem(new DirectoryInfo(local.KeyDirectory));
        if (!builder.Environment.IsDevelopment())
        { protection.ProtectKeysWithCertificate(IdentityKeyCertificates.Load(builder.Configuration, "IdentityKeys:ProtectionCertificate")); }
        builder.Services.Configure<DataProtectionTokenProviderOptions>(options =>
        {
            options.Name = RegistrationPolicy.TokenPurpose;
            options.TokenLifespan = RegistrationPolicy.TokenLifetime;
        });
        builder.Services.AddTransient<DataProtectorTokenProvider<PublicUser>>();
        builder.Services.Configure<IdentityOptions>(options =>
        {
            options.Tokens.ProviderMap[RegistrationPolicy.TokenProvider] = new TokenProviderDescriptor(typeof(DataProtectorTokenProvider<PublicUser>));
            options.Tokens.EmailConfirmationTokenProvider = RegistrationPolicy.TokenProvider;
            options.Password.RequiredLength = RegistrationPolicy.MinimumPasswordLength;
            options.Password.RequireDigit = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireLowercase = false;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequiredUniqueChars = 1;
        });
        builder.Services.Configure<PasswordHasherOptions>(options => options.IterationCount = RegistrationPolicy.HashIterations);
        builder.Services.AddSingleton<ConfirmationProtection>();
        builder.Services.AddSingleton<MailProtection>();
        builder.Services.AddSingleton<MailUnsubscribeTokens>();
        builder.Services.AddSingleton<MailDelivery>();
        builder.Services.AddHostedService<MailWorker>();
        if (mode == "Local") { builder.Services.AddSingleton<IConfirmationDelivery, LocalFileConfirmationDelivery>(); }
        else
        {
            builder.Services.AddResendIdentityEmail(builder.Configuration);
            builder.Services.AddSingleton<IConfirmationDelivery, ResendConfirmationDelivery>();
        }
        builder.Services.AddScoped<AccountLifecycleService>();
        builder.Services.AddHostedService<AccountDeletionWorker>();
        builder.Services.AddScoped<PublicRegistrationService>();
        builder.Services.AddHostedService<ConfirmationOutboxDispatcher>();
        builder.Services.AddHostedService<IdentityRetentionWorker>();
    }

    public static void MapPublicRegistration(this WebApplication app)
    {
        var group = app.MapGroup("/auth/v1");
        group.MapPost("/registrations", async (RegisterRequest request, PublicRegistrationService service, PlatformLocationSelectionValidator locations, CancellationToken token) =>
        {
            if (!RegistrationInput.Email(request.Email)) { return Invalid("email"); }
            if (!RegistrationInput.Password(request.Password)) { return Invalid("password"); }
            if (!ProfileInput.Valid(request.Profile())) { return Invalid("profile"); }
            bool? validLocation = await locations.ValidateAsync(request.Profile(), token);
            if (validLocation is null) { return Results.StatusCode(503); }
            if (!validLocation.Value) { return Invalid("countryId"); }
            return await service.RegisterAsync(request.Email!.Trim(), request.Password!, request.Profile(), token)
                ? Results.StatusCode(202) : Invalid("email");
        }).RequireHuzstudioTurnstile("public_register").Produces(202).ProducesProblem(400).ProducesProblem(429);
        group.MapPost("/email-confirmations/resend", async (ResendConfirmationRequest request, PublicRegistrationService service, CancellationToken token) =>
        {
            if (!RegistrationInput.Email(request.Email)) { return Invalid("email"); }
            await service.ResendAsync(request.Email!.Trim(), token);
            return Results.StatusCode(202);
        }).RequireHuzstudioTurnstile("public_email_resend").Produces(202).ProducesProblem(400).ProducesProblem(429);
        group.MapPost("/email-confirmations", async (ConfirmEmailRequest request, PublicRegistrationService service, CancellationToken token) =>
        {
            if (!RegistrationInput.Confirmation(request)) { return Invalid("$"); }
            return await service.ConfirmAsync(request.UserId!, request.Token!, request.Password!, token) ? Results.NoContent() : Invalid("$");
        }).RequireHuzstudioTurnstile("public_email_confirm").Produces(204).ProducesProblem(400).ProducesProblem(429);
    }

    private static IResult Invalid(string field) => HuzstudioApiResults.Validation(new ApiValidationFailure(field, ApiValidationRule.Invalid));
}

using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Huzstudio.Platform.Identity.PublicApi;

internal static class DineClientProvisioning
{
    internal static bool IsProductionCallback(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == "https"
        && (string.Equals(uri.Host, "dine-v2.huzstudio.com", StringComparison.OrdinalIgnoreCase)
            || string.Equals(uri.Host, "dine.huzstudio.com", StringComparison.OrdinalIgnoreCase))
        && uri.Port == 443 && uri.UserInfo.Length == 0 && uri.Fragment.Length == 0
        && uri.Query.Length == 0 && uri.AbsolutePath == "/auth/callback";

    internal static async Task<int?> ExecuteAsync(WebApplication app, string[] args)
    {
        if (args is not ["--register-dine-client", _] && args is not ["--add-dine-redirect", _]
            && args is not ["--register-dine-resource"]) { return null; }
        await using var scope = app.Services.CreateAsyncScope();
        var clients = scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();
        OpenIddictApplicationDescriptor descriptor;
        if (args is ["--add-dine-redirect", var addedRedirect])
        {
            if (!IsProductionCallback(addedRedirect))
            { throw new InvalidOperationException("Only an exact approved Dine production callback can be added."); }
            var uri = new Uri(addedRedirect);

            var application = await clients.FindByClientIdAsync(DineIdentityPolicy.ClientId)
                ?? throw new InvalidOperationException("The existing Dine client must be registered before adding a callback.");
            descriptor = new();
            await clients.PopulateAsync(descriptor, application);
            if (descriptor.ClientType != ClientTypes.Public
                || !descriptor.Requirements.Contains(Requirements.Features.ProofKeyForCodeExchange)
                || !descriptor.Permissions.Contains(Permissions.GrantTypes.AuthorizationCode)
                || !descriptor.Permissions.Contains(Permissions.Endpoints.Authorization)
                || !descriptor.Permissions.Contains(Permissions.Endpoints.Token)
                || !descriptor.Permissions.Contains(Permissions.Prefixes.Scope + DineIdentityPolicy.Scope))
            { throw new InvalidOperationException("Existing Dine client security requirements are not valid."); }

            if (descriptor.RedirectUris.Add(uri))
            {
                await clients.UpdateAsync(application, descriptor);
            }
            Console.WriteLine("Exact Dine production callback is registered.");
            return 0;
        }

        if (args is ["--register-dine-client", var redirect])
        {
            if (!Uri.TryCreate(redirect, UriKind.Absolute, out var uri) || uri.UserInfo.Length != 0 || uri.Fragment.Length != 0
                || uri.Query.Length != 0 || uri.AbsolutePath != "/auth/callback"
                || uri.Scheme != "https" && !(app.Environment.IsDevelopment() && uri.IsLoopback && uri.Scheme == "http"))
            { throw new InvalidOperationException("Dine requires an exact trusted /auth/callback URI."); }
            descriptor = new() { ClientId = DineIdentityPolicy.ClientId, ClientType = ClientTypes.Public, ConsentType = ConsentTypes.Implicit };
            descriptor.RedirectUris.Add(uri);
            descriptor.Permissions.UnionWith([Permissions.Endpoints.Authorization, Permissions.Endpoints.Token, Permissions.Endpoints.Revocation,
                Permissions.GrantTypes.AuthorizationCode, Permissions.ResponseTypes.Code, Permissions.Prefixes.Scope + DineIdentityPolicy.Scope]);
            descriptor.Requirements.Add(Requirements.Features.ProofKeyForCodeExchange);
        }
        else
        {
            string? secret = app.Configuration["PublicAuth:DineIntrospectionSecret"];
            if (string.IsNullOrWhiteSpace(secret) || secret.Length is < 32 or > 256)
            { throw new InvalidOperationException("A separate private Dine introspection secret of 32 to 256 characters is required."); }
            descriptor = new() { ClientId = DineIdentityPolicy.Audience, ClientType = ClientTypes.Confidential, ClientSecret = secret };
            descriptor.Permissions.Add(Permissions.Endpoints.Introspection);
        }
        if (await clients.FindByClientIdAsync(descriptor.ClientId!) is not null)
        { throw new InvalidOperationException("Client already exists; no implicit update is allowed."); }
        await clients.CreateAsync(descriptor);
        Console.WriteLine("Explicit Dine client registration completed.");
        return 0;
    }
}

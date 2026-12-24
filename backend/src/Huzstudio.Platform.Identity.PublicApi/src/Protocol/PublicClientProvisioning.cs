using OpenIddict.Abstractions;
using Huzstudio.Platform.Media;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Huzstudio.Platform.Identity.PublicApi;

internal static class PublicClientProvisioning
{
    internal static async Task<int?> ExecuteAsync(WebApplication app, string[] args)
    {
        int? dine = await DineClientProvisioning.ExecuteAsync(app, args);
        if (dine is not null) { return dine; }
        if (args is ["--verify-media"])
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            await MediaVerification.VerifyAsync(app.Services.GetRequiredService<IImageStore>(), deadline.Token); return 0;
        }
        if (args is not ["--register-client", var id, var redirect]) { return null; }
        if (id is DineIdentityPolicy.ClientId or DineIdentityPolicy.Audience || id.Length is < 1 or > 100 || id.Any(character => !char.IsAsciiLetterOrDigit(character) && character is not '-' and not '_')
            || !Uri.TryCreate(redirect, UriKind.Absolute, out var uri) || uri.UserInfo.Length != 0 || uri.Fragment.Length != 0
            || uri.Scheme != "https" && !(app.Environment.IsDevelopment() && uri.IsLoopback && uri.Scheme == "http"))
        { throw new InvalidOperationException("A valid client identifier and exact trusted redirect URI are required."); }
        await using var scope = app.Services.CreateAsyncScope();
        var clients = scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();
        if (await clients.FindByClientIdAsync(id) is not null) { throw new InvalidOperationException("Client already exists; no implicit update is allowed."); }
        var client = new OpenIddictApplicationDescriptor { ClientId = id, ClientType = ClientTypes.Public, ConsentType = ConsentTypes.Implicit };
        client.RedirectUris.Add(uri);
        client.Permissions.UnionWith([Permissions.Endpoints.Authorization, Permissions.Endpoints.Token, Permissions.Endpoints.Revocation,
            Permissions.GrantTypes.AuthorizationCode, Permissions.GrantTypes.RefreshToken, Permissions.ResponseTypes.Code,
            Permissions.Scopes.Email, Permissions.Scopes.Profile, Permissions.Prefixes.Scope + "huzstudio.profile", Permissions.Prefixes.Scope + "huzstudio.account"]);
        client.Requirements.Add(Requirements.Features.ProofKeyForCodeExchange);
        await clients.CreateAsync(client);
        Console.WriteLine("Explicit first-party public test client registered.");
        return 0;
    }
}

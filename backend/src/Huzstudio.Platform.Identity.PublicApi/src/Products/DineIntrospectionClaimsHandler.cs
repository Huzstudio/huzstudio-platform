using OpenIddict.Server;

namespace Huzstudio.Platform.Identity.PublicApi;

internal sealed class DineIntrospectionClaimsHandler : IOpenIddictServerHandler<OpenIddictServerEvents.HandleIntrospectionRequestContext>
{
    public ValueTask HandleAsync(OpenIddictServerEvents.HandleIntrospectionRequestContext context)
    {
        if (context.Request.ClientId == DineIdentityPolicy.Audience)
        {
            context.Claims.Remove(PublicAuthPolicy.StampClaim);
            context.Claims.Remove(PublicAuthPolicy.SessionClaim);
        }
        return ValueTask.CompletedTask;
    }
}

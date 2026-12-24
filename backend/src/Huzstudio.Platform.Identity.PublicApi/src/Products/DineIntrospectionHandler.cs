using Microsoft.EntityFrameworkCore;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Huzstudio.Platform.Identity.PublicApi;

/// <summary>Rechecks mutable account/session state for every remote product token validation.</summary>
internal sealed class DineIntrospectionHandler(
    PublicIdentityDbContext database,
    TimeProvider clock,
    ILogger<DineIntrospectionHandler> logger)
    : IOpenIddictServerHandler<OpenIddictServerEvents.ValidateIntrospectionRequestContext>
{
    public async ValueTask HandleAsync(OpenIddictServerEvents.ValidateIntrospectionRequestContext context)
    {
        if (context.Request.ClientId != DineIdentityPolicy.Audience) { return; }
        var principal = context.GenericTokenPrincipal;
        if (principal is null || !principal.GetAudiences().Contains(DineIdentityPolicy.Audience)
            || !principal.HasScope(DineIdentityPolicy.Scope)
            || !Guid.TryParse(principal.GetClaim(PublicAuthPolicy.SessionClaim), out var session))
        {
            logger.LogWarning("Dine introspection rejected token claims.");
            context.Reject(Errors.InvalidToken);
            return;
        }
        string? subject = principal.GetClaim(Claims.Subject);
        string? stamp = principal.GetClaim(PublicAuthPolicy.StampClaim);
        try
        {
            var user = await database.Users.AsNoTracking().SingleOrDefaultAsync(row => row.Id == subject, context.CancellationToken);
            if (user is null || !DineIdentityPolicy.Eligible(user, stamp)
                || !await database.Sessions.AsNoTracking().AnyAsync(row => row.Id == session && row.UserId == subject
                    && row.SecurityStamp == stamp && row.RevokedAt == null && row.ExpiresAt > clock.GetUtcNow(), context.CancellationToken))
            {
                logger.LogWarning("Dine introspection rejected an ineligible user session.");
                context.Reject(Errors.InvalidToken);
            }
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            logger.LogError("Dine introspection validation failed with {FailureType}", error.GetType().Name);
            throw;
        }
    }
}

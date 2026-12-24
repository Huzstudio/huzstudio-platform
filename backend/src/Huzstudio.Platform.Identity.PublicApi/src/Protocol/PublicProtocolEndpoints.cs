using System.Security.Claims;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Huzstudio.Platform.Identity.PublicApi;

internal static class PublicProtocolEndpoints
{
    internal static async Task<IResult> AuthorizeAsync(HttpContext context)
    {
        var request = context.GetOpenIddictServerRequest() ?? throw new InvalidOperationException("Validated protocol request is required.");
        if (request.HasPromptValue(PromptValues.Consent)) { return Reject(Errors.ConsentRequired); }
        if (request.CodeChallengeMethod != CodeChallengeMethods.Sha256) { return Reject(Errors.InvalidRequest); }
        var result = await context.AuthenticateAsync(PublicAuthPolicy.CookieScheme);
        if (!result.Succeeded || result.Principal is null || request.HasPromptValue(PromptValues.Login)) { return Reject(Errors.LoginRequired); }
        var sessions = context.RequestServices.GetRequiredService<PublicSessionService>();
        var user = await sessions.CallerAsync(context, cookieOnly: true);
        if (user is null) { return Reject(Errors.LoginRequired); }
        if (request.MaxAge is { } age && result.Properties?.IssuedUtc is { } issued && DateTimeOffset.UtcNow - issued > TimeSpan.FromSeconds(age))
        { return Reject(Errors.LoginRequired); }
        var principal = Principal(user, result.Principal.FindFirstValue(PublicAuthPolicy.SessionClaim)!, request.GetScopes());
        return Results.SignIn(principal, authenticationScheme: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }
    internal static async Task<IResult> ExchangeAsync(HttpContext context)
    {
        var request = context.GetOpenIddictServerRequest() ?? throw new InvalidOperationException("Validated protocol request is required.");
        if (!request.IsAuthorizationCodeGrantType() && !request.IsRefreshTokenGrantType()) { return Reject(Errors.UnsupportedGrantType); }
        var result = await context.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        if (!result.Succeeded || result.Principal is null) { return Reject(Errors.InvalidGrant); }
        var principal = result.Principal;
        var database = context.RequestServices.GetRequiredService<PublicIdentityDbContext>();
        string? userId = principal.GetClaim(Claims.Subject);
        var user = await database.Users.AsNoTracking().SingleOrDefaultAsync(user => user.Id == userId, context.RequestAborted);
        if (user is null || !DineIdentityPolicy.Eligible(user, principal.GetClaim(PublicAuthPolicy.StampClaim))
            || !Guid.TryParse(principal.GetClaim(PublicAuthPolicy.SessionClaim), out var session)
            || !await database.Sessions.AnyAsync(row => row.Id == session && row.UserId == user.Id && row.RevokedAt == null && row.ExpiresAt > DateTimeOffset.UtcNow, context.RequestAborted))
        { return Reject(Errors.InvalidGrant); }
        if (request.IsRefreshTokenGrantType() && !string.IsNullOrEmpty(request.Scope))
        {
            principal.SetScopes(request.GetScopes());
            principal.SetResources(DineIdentityPolicy.Resources(principal.GetScopes()));
        }
        return Results.SignIn(principal, authenticationScheme: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }
    private static ClaimsPrincipal Principal(PublicUser user, string session, IEnumerable<string> scopes)
    {
        var identity = new ClaimsIdentity(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme, Claims.Name, Claims.Role);
        identity.SetClaim(Claims.Subject, user.Id).SetClaim(PublicAuthPolicy.SessionClaim, session).SetClaim(PublicAuthPolicy.StampClaim, user.SecurityStamp);
        var principal = new ClaimsPrincipal(identity);
        principal.SetScopes(scopes);
        principal.SetResources(DineIdentityPolicy.Resources(principal.GetScopes()));
        principal.SetDestinations(claim => claim.Type is Claims.Subject or PublicAuthPolicy.SessionClaim or PublicAuthPolicy.StampClaim ? [Destinations.AccessToken] : []);
        return principal;
    }
    private static IResult Reject(string error) => Results.Forbid(new AuthenticationProperties(new Dictionary<string, string?>
    {
        [OpenIddictServerAspNetCoreConstants.Properties.Error] = error
    }), [OpenIddictServerAspNetCoreDefaults.AuthenticationScheme]);
}

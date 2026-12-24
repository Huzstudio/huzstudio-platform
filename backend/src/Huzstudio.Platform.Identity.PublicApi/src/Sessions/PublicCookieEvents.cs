using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Huzstudio.Platform.Identity.PublicApi;

internal sealed class PublicCookieEvents(PublicIdentityDbContext database, TimeProvider clock) : CookieAuthenticationEvents
{
    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        string? id = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        string? stamp = context.Principal?.FindFirstValue(PublicAuthPolicy.StampClaim);
        bool valid = Guid.TryParse(context.Principal?.FindFirstValue(PublicAuthPolicy.SessionClaim), out var session)
            && await database.Sessions.AnyAsync(row => row.Id == session && row.UserId == id && row.SecurityStamp == stamp && row.RevokedAt == null
                && row.ExpiresAt > clock.GetUtcNow() && database.Users.Any(user => user.Id == id && user.EmailConfirmed && !user.Disabled && user.SecurityStamp == stamp), context.HttpContext.RequestAborted);
        if (!valid) { context.RejectPrincipal(); }
    }
    public override Task RedirectToLogin(RedirectContext<CookieAuthenticationOptions> context) { context.Response.StatusCode = 401; return Task.CompletedTask; }
    public override Task RedirectToAccessDenied(RedirectContext<CookieAuthenticationOptions> context) { context.Response.StatusCode = 403; return Task.CompletedTask; }
}

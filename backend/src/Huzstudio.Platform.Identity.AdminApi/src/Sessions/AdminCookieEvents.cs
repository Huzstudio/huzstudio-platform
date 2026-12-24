using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Huzstudio.Platform.Identity.AdminApi;

internal sealed class AdminCookieEvents(AdminSessionService sessions) : CookieAuthenticationEvents
{
    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        if (context.HttpContext.Request.Headers.ContainsKey("Authorization") || context.Principal is null
            || await sessions.ValidateAsync(context.Principal, true, context.HttpContext.RequestAborted) is null) { context.RejectPrincipal(); }
    }
    public override Task RedirectToLogin(RedirectContext<CookieAuthenticationOptions> context) { context.Response.StatusCode = 401; return Task.CompletedTask; }
    public override Task RedirectToAccessDenied(RedirectContext<CookieAuthenticationOptions> context) { context.Response.StatusCode = 403; return Task.CompletedTask; }
}

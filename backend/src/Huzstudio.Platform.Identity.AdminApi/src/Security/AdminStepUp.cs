namespace Huzstudio.Platform.Identity.AdminApi;

/// <summary>Short re-authentication window bound to one admin session for irreversible or dual-control actions.</summary>
internal static class AdminStepUp
{
    internal const string Header = "X-Admin-Step-Up";
    internal static readonly TimeSpan Window = TimeSpan.FromMinutes(10);
    internal static IResult? Require(HttpContext context, AdminSessionService sessions, AdminActor actor)
    {
        if (sessions.Elevated(actor)) { return null; }
        context.Response.Headers[Header] = "required";
        return Results.StatusCode(403);
    }
}

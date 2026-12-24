using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;

namespace Huzstudio.Platform.Identity.PublicApi;

internal static class AccountLifecycleEndpoints
{
    internal static void MapAccountLifecycle(this WebApplication app)
    {
        var group = app.MapGroup("/auth/v1/account");
        group.MapGet("/", async (HttpContext context, PublicSessionService sessions) =>
        {
            var user = await sessions.CallerAsync(context, "huzstudio.account");
            return user is null ? Results.Unauthorized() : Results.Ok(new AccountLifecycleStatus(user.FrozenAt is not null, user.DeletionRequestedAt, user.DeletionScheduledAt));
        });
        foreach (bool delete in new[] { false, true })
        {
            bool deletion = delete;
            group.MapPost(deletion ? "/deletion" : "/freeze", async (AccountLifecycleRequest request, HttpContext context, PublicSessionService sessions, AccountLifecycleService lifecycle) =>
            {
                if (!context.Request.Headers.ContainsKey("Authorization"))
                {
                    try { await context.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(context); }
                    catch (AntiforgeryValidationException) { return Results.BadRequest(); }
                }
                var user = await sessions.CallerAsync(context, "huzstudio.account");
                if (user is null) { return Results.Unauthorized(); }
                if (!await lifecycle.RequestAsync(user.Id, request, deletion, context.RequestAborted)) { return Results.BadRequest(); }
                await context.SignOutAsync(PublicAuthPolicy.CookieScheme);
                return Results.NoContent();
            });
        }
    }
}

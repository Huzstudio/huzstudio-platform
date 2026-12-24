using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.PublicApi;

internal static class LanguagePreferenceEndpoints
{
    private const string ClaimType = "huzstudio:application-language";

    internal static void MapLanguagePreference(this WebApplication app)
    {
        var group = app.MapGroup("/auth/v1/preferences/language");
        group.MapGet("/", async (HttpContext context, PublicSessionService sessions, PublicIdentityDbContext database) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var user = await sessions.CallerAsync(context);
            user ??= await sessions.CallerAsync(context, "huzstudio.account");
            if (user is null && context.Request.Headers.ContainsKey("Authorization"))
            {
                user = await sessions.CallerAsync(context, DineIdentityPolicy.Scope, requiredAudience: DineIdentityPolicy.Audience);
            }
            if (user is null) { return Results.Unauthorized(); }
            string? language = await database.UserClaims.AsNoTracking().Where(row => row.UserId == user.Id && row.ClaimType == ClaimType)
                .Select(row => row.ClaimValue).FirstOrDefaultAsync(context.RequestAborted);
            return Results.Ok(new LanguagePreference(language is "tr" or "en" or "ru" ? language : "auto"));
        }).Produces<LanguagePreference>(200).ProducesProblem(401);

        group.MapPut("/", async (LanguagePreference request, HttpContext context, PublicSessionService sessions, PublicIdentityDbContext database) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var user = await sessions.CallerAsync(context, "huzstudio.account");
            if (user is null) { return Results.Unauthorized(); }
            if (!context.Request.Headers.ContainsKey("Authorization"))
            {
                try { await context.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(context); }
                catch (AntiforgeryValidationException) { return Results.BadRequest(); }
            }
            if (request.Language is not ("auto" or "tr" or "en" or "ru")) { return PublicAccountEndpoints.Invalid("language"); }
            await using var transaction = await database.Database.BeginTransactionAsync(context.RequestAborted);
            await database.Users.FromSqlInterpolated($"SELECT * FROM \"AspNetUsers\" WHERE \"Id\" = {user.Id} FOR UPDATE").SingleAsync(context.RequestAborted);
            var claims = await database.UserClaims.Where(row => row.UserId == user.Id && row.ClaimType == ClaimType).ToListAsync(context.RequestAborted);
            database.UserClaims.RemoveRange(claims);
            if (request.Language != "auto")
            {
                database.UserClaims.Add(new IdentityUserClaim<string> { UserId = user.Id, ClaimType = ClaimType, ClaimValue = request.Language });
            }
            await database.SaveChangesAsync(context.RequestAborted);
            await transaction.CommitAsync(context.RequestAborted);
            return Results.NoContent();
        }).Produces(204).ProducesProblem(400).ProducesProblem(401);
    }
}

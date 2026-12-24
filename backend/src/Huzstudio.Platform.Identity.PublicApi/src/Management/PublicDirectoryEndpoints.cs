using Huzstudio.Platform.Hosting;
using System.Security.Cryptography;
using System.Text.Json;
using Huzstudio.Platform.Identity.Hosting;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.PublicApi;

internal static class PublicDirectoryEndpoints
{
    internal static void MapPublicDirectory(this WebApplication app)
    {
        string? secret = app.Configuration["Management:SigningKey"];
        if (string.IsNullOrEmpty(secret)) { return; }
        var assertions = new ManagementAssertion(secret);
        app.MapGet("/internal/admin/v1/billing-owner-summaries", async (HttpContext context, PublicIdentityDbContext database) =>
        {
            string header = context.Request.Headers.Authorization.ToString();
            string? actor = header.StartsWith("Bearer ", StringComparison.Ordinal) ? await assertions.ValidateAsync(header[7..], "public-billing-owners.read", target: context.Request.Path + context.Request.QueryString) : null;
            if (actor is null) { return Results.Unauthorized(); }
            string[] ids = context.Request.Query["ids"].ToString().Split(',');
            if (context.Request.QueryString.ToString().Length > 8192 || context.Request.Query.Count != 1 || ids.Length is < 1 or > 125 || ids.Any(x => !Guid.TryParseExact(x, "D", out _))) { return Results.BadRequest(); }
            var items = await (from user in database.Users.AsNoTracking()
                               where ids.Contains(user.Id)
                               join profile in database.Profiles.AsNoTracking() on user.Id equals profile.UserId into profiles
                               from profile in profiles.DefaultIfEmpty()
                               select new { user.Id, user.Email, firstName = profile == null ? "" : profile.FirstName, lastName = profile == null ? "" : profile.LastName }).ToArrayAsync(context.RequestAborted);
            return Results.Ok(new { items });
        });
        app.MapPublicUserManagement(assertions);
        app.MapPublicOperatorInsights(assertions);
        app.MapMailManagement(assertions);
        var protector = app.Services.GetRequiredService<IDataProtectionProvider>().CreateProtector("Huzstudio.Public.AdminDirectory.Cursor.v1");
        app.MapGet("/internal/admin/v1/users", async (int? pageSize, string? search, string? cursor, string? state, long? countryId, HttpContext context, PublicIdentityDbContext database) =>
        {
            string authorization = context.Request.Headers.Authorization.ToString();
            string? actor = authorization.StartsWith("Bearer ", StringComparison.Ordinal) ? await assertions.ValidateAsync(authorization[7..], target: context.Request.Path + context.Request.QueryString) : null;
            if (actor is null) { return Results.Unauthorized(); }
            int size = pageSize ?? 25; search = (search ?? "").Trim().ToUpperInvariant(); state ??= "";
            if (size is < 1 or > 100 || search.Length > 100 || search.Any(char.IsControl) || cursor?.Length > 4096
                || state is not ("" or "active" or "frozen" or "deletion" or "disabled" or "unconfirmed" or "mfa" or "no_mfa") || countryId is < 1) { return Results.BadRequest(); }
            // The cursor is bound to the full filter, not only to the search text.
            string binding = search + "|" + state + "|" + countryId;
            PublicDirectoryCursor? after = null;
            if (cursor is not null)
            {
                try { after = JsonSerializer.Deserialize<PublicDirectoryCursor>(protector.Unprotect(cursor)); }
                catch (Exception error) when (error is CryptographicException or JsonException or FormatException) { return Results.BadRequest(); }
                if (after is null || after.Actor != actor || after.Search != binding || after.ExpiresAt <= DateTimeOffset.UtcNow) { return Results.BadRequest(); }
            }
            var query = database.Users.AsNoTracking().Where(user => user.NormalizedEmail != null);
            if (search.Length > 0) { query = query.Where(user => user.NormalizedEmail!.StartsWith(search)); }
            query = state switch
            {
                "active" => query.Where(user => user.EmailConfirmed && !user.Disabled && user.FrozenAt == null && user.DeletionRequestedAt == null),
                "frozen" => query.Where(user => user.FrozenAt != null),
                "deletion" => query.Where(user => user.DeletionScheduledAt != null),
                "disabled" => query.Where(user => user.Disabled),
                "unconfirmed" => query.Where(user => !user.EmailConfirmed),
                "mfa" => query.Where(user => user.TwoFactorEnabled),
                "no_mfa" => query.Where(user => !user.TwoFactorEnabled && user.EmailConfirmed),
                _ => query
            };
            if (countryId is not null) { query = query.Where(user => database.Profiles.Any(profile => profile.UserId == user.Id && profile.CountryId == countryId)); }
            if (after is not null) { query = query.Where(user => string.Compare(user.NormalizedEmail, after.After) > 0); }
            var selected = await (from user in query
                                  join profile in database.Profiles.AsNoTracking() on user.Id equals profile.UserId into profiles
                                  from profile in profiles.DefaultIfEmpty()
                                  orderby user.NormalizedEmail
                                  select new
                                  {
                                      Entry = new PublicDirectoryEntry(user.Id, user.Email, profile == null ? "" : profile.FirstName, profile == null ? "" : profile.LastName, user.EmailConfirmed, user.Disabled,
                                          user.FrozenAt, user.DeletionScheduledAt, user.TwoFactorEnabled, profile == null ? null : profile.CountryId),
                                      user.NormalizedEmail
                                  })
                                  .Take(size + 1).ToArrayAsync(context.RequestAborted);
            string? next = selected.Length > size ? protector.Protect(JsonSerializer.Serialize(new PublicDirectoryCursor(actor, binding, selected[size - 1].NormalizedEmail!, DateTimeOffset.UtcNow.AddMinutes(15)))) : null;
            return Results.Ok(new PublicDirectoryPage(selected.Take(size).Select(row => row.Entry).ToArray(), next));
        }).Produces<PublicDirectoryPage>().ProducesProblem(401).ProducesProblem(400);
    }
}

using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Huzstudio.Platform.Identity.AdminApi;

internal static partial class SiteVisitEndpoints
{
    [GeneratedRegex("^/(?:[a-z][a-z0-9-]{0,40})?$", RegexOptions.CultureInvariant)]
    private static partial Regex RoutePattern();
    internal static string? NormalizeCountry(string? value)
    {
        if (value is not { Length: 2 } || !value.All(character => character is >= 'A' and <= 'Z' or >= 'a' and <= 'z')) { return null; }
        string code = value.ToUpperInvariant();
        return code is "XX" or "ZZ" ? null : code;
    }
    internal static bool KnownSite(string? site) => site is "auth" or "account" or "dine";
    internal static void AddSiteVisits(this WebApplicationBuilder builder)
    {
        foreach (string site in new[] { "auth", "account", "dine" })
        {
            string? key = builder.Configuration["SiteVisits:Keys:" + site];
            if (!string.IsNullOrEmpty(key) && Convert.FromBase64String(key).Length < 32) { throw new InvalidOperationException("Site visits require separate keys with at least 32 random bytes."); }
        }
    }
    internal static SiteVisit? Parse(SiteVisitEvent? input, DateTimeOffset now)
    {
        if (input is null || input.Id == Guid.Empty || !KnownSite(input.Site) || input.IpAddress is not { Length: <= 45 }
            || !IPAddress.TryParse(input.IpAddress, out var ip) || input.Route is null || !RoutePattern().IsMatch(input.Route)
            || input.UserAgent is not { Length: <= 512 } || input.UserAgent.Any(char.IsControl)) { return null; }
        if (ip.IsIPv4MappedToIPv6) { ip = ip.MapToIPv4(); }
        string ua = input.UserAgent.ToLowerInvariant();
        return new()
        {
            Id = input.Id,
            Site = input.Site!,
            IpAddress = ip.ToString(),
            CountryCode = NormalizeCountry(input.CountryCode),
            Route = input.Route,
            CreatedAt = now,
            Browser = ua.Contains("bot", StringComparison.Ordinal) || ua.Contains("spider", StringComparison.Ordinal) ? "bot"
                : ua.Contains("edg/", StringComparison.Ordinal) ? "Edge" : ua.Contains("firefox", StringComparison.Ordinal) || ua.Contains("fxios", StringComparison.Ordinal) ? "Firefox"
                : ua.Contains("chrome", StringComparison.Ordinal) || ua.Contains("crios", StringComparison.Ordinal) ? "Chrome" : ua.Contains("safari", StringComparison.Ordinal) ? "Safari" : "unknown",
            Device = ua.Contains("bot", StringComparison.Ordinal) || ua.Contains("spider", StringComparison.Ordinal) ? "bot" : ua.Contains("ipad", StringComparison.Ordinal) || ua.Contains("tablet", StringComparison.Ordinal) ? "tablet"
                : ua.Contains("mobile", StringComparison.Ordinal) ? "mobile" : ua.Contains("windows", StringComparison.Ordinal) || ua.Contains("macintosh", StringComparison.Ordinal) || ua.Contains("linux", StringComparison.Ordinal) ? "desktop" : "unknown"
        };
    }
    internal static void MapSiteVisits(this WebApplication app)
    {
        app.MapPost("/admin/v1/site-visits/ingest", async (HttpContext context, AdminIdentityDbContext database, IConfiguration config, TimeProvider clock) =>
        {
            if (context.Request.ContentLength is null or <= 0 or > 2048) { return Results.BadRequest(); }
            byte[] body = new byte[(int)context.Request.ContentLength.Value];
            try { await context.Request.Body.ReadExactlyAsync(body, context.RequestAborted); }
            catch (EndOfStreamException) { return Results.BadRequest(); }
            SiteVisitEvent? input;
            try { input = JsonSerializer.Deserialize<SiteVisitEvent>(body, new JsonSerializerOptions(JsonSerializerDefaults.Web)); }
            catch (JsonException) { return Results.BadRequest(); }
            if (!KnownSite(input?.Site)) { return Results.BadRequest(); }
            string? key = config["SiteVisits:Keys:" + input!.Site];
            if (string.IsNullOrEmpty(key) || !SiteVisitSignature.Validate(key, context.Request.Headers["X-Visit-Time"].ToString(), context.Request.Headers["X-Visit-Signature"].ToString(), body, clock.GetUtcNow())) { return Results.Unauthorized(); }
            var row = Parse(input, clock.GetUtcNow());
            if (row is null) { return Results.BadRequest(); }
            database.SiteVisits.Add(row);
            try { await database.SaveChangesAsync(context.RequestAborted); }
            catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }) { /* Signed retries are idempotent. */ }
            return Results.NoContent();
        }).AllowAnonymous();
        app.MapGet("/admin/v1/site-visits", async (string? site, string? ip, string? cursor, HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, AdminCursorCodec cursors, TimeProvider clock) =>
        {
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            if (site is not null && !KnownSite(site)) { return Results.BadRequest(); }
            if (ip is not null)
            {
                if (ip.Length > 45 || !IPAddress.TryParse(ip, out var address)) { return Results.BadRequest(); }
                ip = (address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address).ToString();
            }
            string kind = "site-visits:" + site + ":" + ip;
            if (!cursors.TryDecode(cursor, kind, actor.User.Id, out var after)) { return Results.BadRequest(); }
            DateTimeOffset cutoff = clock.GetUtcNow().AddDays(-30);
            var query = database.SiteVisits.AsNoTracking().Where(row => row.CreatedAt >= cutoff);
            if (site is not null) { query = query.Where(row => row.Site == site); }
            if (ip is not null) { query = query.Where(row => row.IpAddress == ip); }
            if (after is not null)
            {
                var id = Guid.Parse(after.Id);
                query = query.Where(row => EF.Functions.LessThan(ValueTuple.Create(row.CreatedAt, row.Id), ValueTuple.Create(after.Time, id)));
            }
            var rows = await query.OrderByDescending(row => row.CreatedAt).ThenByDescending(row => row.Id).Take(26).ToArrayAsync(context.RequestAborted);
            var page = rows.Take(25).ToArray();
            sessions.Audit(actor.User.Id, "site_visit", null, "site_visits_read");
            await database.SaveChangesAsync(context.RequestAborted);
            context.Response.Headers.CacheControl = "no-store";
            return Results.Ok(new { items = page, nextCursor = rows.Length > 25 ? cursors.Encode(kind, actor.User.Id, page[^1].CreatedAt, page[^1].Id.ToString()) : null });
        }).RequireAuthorization(AdminPermissions.SiteVisitsRead);
    }
}

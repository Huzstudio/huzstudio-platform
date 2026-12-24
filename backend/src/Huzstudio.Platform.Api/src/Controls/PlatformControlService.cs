using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Api;

/// <summary>Admin-managed announcements and feature flags behind the platform management assertion.</summary>
internal sealed class PlatformControlService(OrganizationsDbContext database)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    internal static string? Scope(string route, bool write) => route.Split('/')[0] switch
    {
        "announcements" => write ? "platform-announcements.manage" : "platform-announcements.read",
        "feature-flags" => write ? "platform-flags.manage" : "platform-flags.read",
        _ => null
    };
    internal async Task<IResult> ExecuteAsync(string route, string actor, HttpContext context, byte[] body)
    {
        string[] path = route.Split('/'); string method = context.Request.Method; var token = context.RequestAborted; var now = DateTimeOffset.UtcNow;
        if (path[0] == "announcements")
        {
            if (path.Length == 1 && method == "GET")
            {
                return Results.Ok(await database.Announcements.AsNoTracking().Where(row => row.EndsAt > now.AddDays(-30)).OrderByDescending(row => row.StartsAt).Take(100)
                    .Select(row => new { row.Id, row.Product, row.Severity, row.Message, row.StartsAt, row.EndsAt, row.CreatedBy, row.CreatedAt, version = row.Version.ToString("N"), active = row.StartsAt <= now && row.EndsAt > now }).ToArrayAsync(token));
            }
            if (path.Length == 1 && method == "POST")
            {
                var request = JsonSerializer.Deserialize<PlatformAnnouncementRequest>(body, Json);
                if (request is null || !request.Valid) { return Results.BadRequest(); }
                if (await database.Announcements.CountAsync(row => row.EndsAt > now, token) >= 20) { return Results.Conflict(); }
                var row = new PlatformAnnouncement { Product = request.Product!, Severity = request.Severity!, Message = request.Message!.Trim(), StartsAt = request.StartsAt!.Value, EndsAt = request.EndsAt!.Value, CreatedBy = actor };
                database.Announcements.Add(row); await SaveAsync(actor, "announcement_created", row.Id.ToString(), token);
                return Results.Created("/admin/v1/announcements/" + row.Id, new { id = row.Id });
            }
            if (path.Length == 2 && Guid.TryParse(path[1], out var id) && method is "PUT" or "DELETE")
            {
                var row = await database.Announcements.SingleOrDefaultAsync(item => item.Id == id, token); if (row is null) { return Results.NotFound(); }
                if (Precondition(context, row.Version) is { } condition) { return condition; }
                if (method == "DELETE") { row.EndsAt = now < row.StartsAt ? row.StartsAt : now; }
                else
                {
                    var request = JsonSerializer.Deserialize<PlatformAnnouncementRequest>(body, Json);
                    if (request is null || !request.Valid) { return Results.BadRequest(); }
                    row.Product = request.Product!; row.Severity = request.Severity!; row.Message = request.Message!.Trim(); row.StartsAt = request.StartsAt!.Value; row.EndsAt = request.EndsAt!.Value;
                }
                row.Version = Guid.NewGuid(); await SaveAsync(actor, method == "DELETE" ? "announcement_ended" : "announcement_updated", id.ToString(), token);
                context.Response.Headers.ETag = ETag(row.Version); return Results.NoContent();
            }
            return Results.NotFound();
        }
        if (path.Length == 1 && method == "GET")
        {
            var rows = await database.FeatureFlags.AsNoTracking().OrderBy(row => row.Key).Take(200).ToArrayAsync(token);
            return Results.Ok(rows.Select(View));
        }
        if (path.Length == 1 && method == "POST")
        {
            var request = JsonSerializer.Deserialize<PlatformFeatureFlagRequest>(body, Json);
            if (request is null || !request.Valid(true)) { return Results.BadRequest(); }
            if (await database.FeatureFlags.AnyAsync(row => row.Key == request.Key, token) || await database.FeatureFlags.CountAsync(token) >= 200) { return Results.Conflict(); }
            var row = new PlatformFeatureFlag { Key = request.Key! }; Apply(row, request, actor); database.FeatureFlags.Add(row);
            await SaveAsync(actor, "feature_flag_created", row.Key, token); return Results.Created("/admin/v1/feature-flags/" + row.Key, new { key = row.Key });
        }
        if (path.Length == 2)
        {
            string key = path[1];
            var row = await database.FeatureFlags.SingleOrDefaultAsync(item => item.Key == key, token); if (row is null) { return Results.NotFound(); }
            if (method == "GET") { context.Response.Headers.ETag = ETag(row.Version); return Results.Ok(View(row)); }
            if (Precondition(context, row.Version) is { } condition) { return condition; }
            if (method == "DELETE") { database.FeatureFlags.Remove(row); await SaveAsync(actor, "feature_flag_deleted", key, token); return Results.NoContent(); }
            if (method == "PUT")
            {
                var request = JsonSerializer.Deserialize<PlatformFeatureFlagRequest>(body, Json);
                if (request is null || !request.Valid(false)) { return Results.BadRequest(); }
                Apply(row, request, actor); row.Version = Guid.NewGuid(); await SaveAsync(actor, "feature_flag_updated", key, token);
                context.Response.Headers.ETag = ETag(row.Version); return Results.NoContent();
            }
        }
        return Results.NotFound();
    }
    private static void Apply(PlatformFeatureFlag row, PlatformFeatureFlagRequest request, string actor)
    {
        row.Description = request.Description!.Trim(); row.Enabled = request.Enabled!.Value; row.Percentage = request.Percentage!.Value;
        row.Products = JsonSerializer.Serialize(request.Products!.Distinct().Order().ToArray()); row.Organizations = JsonSerializer.Serialize(request.Organizations!.Distinct().Order().ToArray());
        row.UpdatedBy = actor; row.UpdatedAt = DateTimeOffset.UtcNow;
    }
    private static object View(PlatformFeatureFlag row) => new
    {
        row.Key,
        row.Description,
        row.Enabled,
        products = JsonSerializer.Deserialize<string[]>(row.Products),
        organizations = JsonSerializer.Deserialize<string[]>(row.Organizations),
        row.Percentage,
        row.UpdatedBy,
        row.UpdatedAt,
        version = row.Version.ToString("N")
    };
    private async Task SaveAsync(string actor, string action, string target, CancellationToken token)
    { database.Audit.Add(new() { ActorId = actor, Action = action, TargetId = target }); await database.SaveChangesAsync(token); }
    private static string ETag(Guid value) => "\"" + value.ToString("N") + "\"";
    private static IResult? Precondition(HttpContext context, Guid value) => !context.Request.Headers.ContainsKey("If-Match") ? Results.StatusCode(428) : context.Request.Headers.IfMatch.ToString() != ETag(value) ? Results.StatusCode(412) : null;
}

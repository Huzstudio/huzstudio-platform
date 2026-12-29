using System.Net.Mail;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.AdminApi;

internal static class StudioEndpoints
{
    private static readonly Dictionary<string, Dictionary<string, string>> Catalog = LoadCatalog();

    private static Dictionary<string, Dictionary<string, string>> LoadCatalog()
    {
        using var source = typeof(StudioEndpoints).Assembly.GetManifestResourceStream("StudioCatalog");
        return JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(source!)!;
    }

    private static bool Extra(string key) =>
        key.Split('.') is ["extra", "blog" or "faq", { Length: 13 } id] && id.All(char.IsAsciiDigit);

    private static bool ValidExtra(string key, string value)
    {
        if (value.Length == 0) { return true; }
        try
        {
            var parts = JsonSerializer.Deserialize<string[]>(value);
            if (parts is not [string title, string body, string image] || string.IsNullOrWhiteSpace(title)
                || title.Length > 160 || string.IsNullOrWhiteSpace(body)) { return false; }
            return image.Length == 0 || (key.StartsWith("extra.blog.", StringComparison.Ordinal)
                && ValidUrl(image));
        }
        catch (JsonException) { return false; }
    }

    private static bool ValidUrl(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var url) && url.Scheme == Uri.UriSchemeHttps
        && url.UserInfo.Length == 0 && !value.Any(char.IsWhiteSpace) && !value.Contains((char)92);

    internal static bool Valid(string language, string key, string? value)
    {
        if (!Catalog.TryGetValue(language, out var defaults) || value is null || value.Length > 2000 || value.Contains('\0')) { return false; }
        if (Extra(key)) { return ValidExtra(key, value); }
        if (!defaults.TryGetValue(key, out string? original) || string.IsNullOrWhiteSpace(value)) { return false; }
        if (value == original) { return true; }
        if (key == "site.email")
        {
            return System.Net.Mail.MailAddress.TryCreate(value, out var email) && email.Address == value
                && !value.Any(c => c is '?' or '#' or '&' or '%' || char.IsControl(c));
        }
        if (key.Split('.') is ["tech", _, "href" or "image"] || key.StartsWith("links.", StringComparison.Ordinal) || key.StartsWith("images.", StringComparison.Ordinal))
        {
            return ValidUrl(value);
        }
        return true;
    }

    internal static void MapStudio(this WebApplication app)
    {
        app.MapGet("/admin/v1/studio/published/{language}", async (string language, AdminIdentityDbContext database, CancellationToken token) =>
        {
            if (!Catalog.TryGetValue(language, out var defaults)) { return Results.NotFound(); }
            string prefix = "studio." + language + ".";
            var rows = await database.Settings.AsNoTracking().Where(x => x.Key.StartsWith(prefix)).Select(x => new { x.Key, x.Value }).ToListAsync(token);
            return Results.Ok(rows.Where(x => defaults.ContainsKey(x.Key[prefix.Length..]) || Extra(x.Key[prefix.Length..])).ToDictionary(x => x.Key[prefix.Length..], x => x.Value));
        }).AllowAnonymous();

        var group = app.MapGroup("/admin/v1/studio").RequireAuthorization(AdminPermissions.StudioManage).AddEndpointFilter<AdminCsrfFilter>();
        MapMessages(app, group);
        group.MapGet("/{language}", async (string language, HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database) =>
        {
            if (!Catalog.TryGetValue(language, out var defaults)) { return Results.NotFound(); }
            var actor = await sessions.ActorAsync(context);
            if (actor is null) { return Results.Unauthorized(); }
            string prefix = "studio." + language + ".";
            var rows = await database.Settings.AsNoTracking().Where(x => x.Key.StartsWith(prefix)).ToDictionaryAsync(x => x.Key, context.RequestAborted);
            var revision = rows.GetValueOrDefault(prefix + "revision");
            context.Response.Headers.ETag = AdminResults.ETag((revision?.Version ?? Guid.Empty).ToString("N"));
            context.Response.Headers.CacheControl = "no-store";
            sessions.Audit(actor.User.Id, "studio", language, "studio_read");
            await database.SaveChangesAsync(context.RequestAborted);
            return Results.Ok(new
            {
                updatedAt = revision?.UpdatedAt,
                fields = defaults.Concat(rows.Keys.Select(key => key[prefix.Length..]).Where(Extra).OrderDescending().Select(key => KeyValuePair.Create(key, ""))).Select(pair => new { key = pair.Key, original = pair.Value, value = rows.GetValueOrDefault(prefix + pair.Key)?.Value ?? pair.Value })
            });
        });
        group.MapPut("/{language}", async (string language, Dictionary<string, string> changes, HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, TimeProvider clock) =>
        {
            if (changes.Count is 0 or > 100 || changes.Any(pair => !Valid(language, pair.Key, pair.Value))) { return AdminResults.Invalid("changes"); }
            var token = context.RequestAborted;
            await using var transaction = await database.Database.BeginTransactionAsync(token);
            await AdminSecurityLock.AcquireAsync(database, token);
            var actor = await sessions.ActorAsync(context);
            if (actor is null) { return Results.Unauthorized(); }
            if (!actor.Permissions.Contains(AdminPermissions.StudioManage)) { return Results.Forbid(); }
            string prefix = "studio." + language + ".";
            var rows = await database.Settings.Where(x => x.Key.StartsWith(prefix)).ToDictionaryAsync(x => x.Key, token);
            var revision = rows.GetValueOrDefault(prefix + "revision");
            if (AdminResults.Precondition(context, (revision?.Version ?? Guid.Empty).ToString("N")) is { } failure) { return failure; }
            int entries = rows.Keys.Count(k => Extra(k[prefix.Length..]));
            foreach (var (key, value) in changes.Where(c => Extra(c.Key)))
            {
                if (value.Length == 0 && rows.ContainsKey(prefix + key)) { entries--; }
                else if (value.Length > 0 && !rows.ContainsKey(prefix + key)) { entries++; }
            }
            if (entries > 100) { return AdminResults.Invalid("entries"); }
            var version = Guid.NewGuid();
            foreach (var (key, value) in changes.Append(new KeyValuePair<string, string>("revision", "published")))
            {
                if (value.Length == 0)
                {
                    if (rows.TryGetValue(prefix + key, out var deleted)) { database.Settings.Remove(deleted); }
                    continue;
                }
                if (!rows.TryGetValue(prefix + key, out var row))
                {
                    row = new AdminSetting { Key = prefix + key };
                    database.Settings.Add(row);
                }
                row.Value = value;
                row.Version = version;
                row.UpdatedAt = clock.GetUtcNow();
                row.UpdatedBy = actor.User.Id;
            }
            sessions.Audit(actor.User.Id, "studio", language, "studio_published");
            await database.SaveChangesAsync(token);
            await transaction.CommitAsync(token);
            context.Response.Headers.ETag = AdminResults.ETag(version.ToString("N"));
            return Results.NoContent();
        });
    }

    private static void MapMessages(WebApplication app, RouteGroupBuilder group)
    {
        app.MapPost("/admin/v1/studio/contact", SubmitAsync).AllowAnonymous()
            .WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(16384));
        group.MapGet("/messages", MessagesAsync);
    }

    private static async Task<IResult> SubmitAsync(StudioContactRequest request, AdminIdentityDbContext database,
        TimeProvider clock, CancellationToken token)
    {
        string email = request.Email?.Trim() ?? "";
        string body = request.Body?.Trim() ?? "";
        string key = $"pages.topics.{request.Topic}";
        if (request.Language is null || !Catalog.TryGetValue(request.Language, out var defaults)
            || !defaults.TryGetValue(key, out var subject)
            || body.Length is 0 or > 1200 || body.Contains('\0')
            || email.Length > 254 || email.Any(c => char.IsControl(c) || char.IsWhiteSpace(c))
            || !MailAddress.TryCreate(email, out var address) || address.Address != email || !address.Host.Contains('.'))
        {
            return Results.BadRequest();
        }

        var now = clock.GetUtcNow();
        var recent = database.StudioMessages.Where(x => x.CreatedAt > now.AddMinutes(-10)).OrderByDescending(x => x.CreatedAt);
        string normalized = email.ToLowerInvariant();
        if (await recent.Skip(99).AnyAsync(token)
            || await recent.Where(x => x.Email.ToLower() == normalized).Skip(2).AnyAsync(token))
        {
            return Results.StatusCode(StatusCodes.Status429TooManyRequests);
        }

        string setting = $"studio.{request.Language}.{key}";
        var custom = await database.Settings.Where(x => x.Key == setting).Select(x => x.Value).SingleOrDefaultAsync(token);
        database.StudioMessages.Add(new StudioMessage
        {
            Email = email,
            Subject = custom ?? subject,
            Body = body,
            CreatedAt = now
        });
        await database.SaveChangesAsync(token);
        return Results.NoContent();
    }

    private static async Task<IResult> MessagesAsync(long? cursor, HttpContext context, AdminSessionService sessions,
        AdminIdentityDbContext database, CancellationToken token)
    {
        var actor = await sessions.ActorAsync(context);
        if (actor is null) { return Results.Unauthorized(); }
        context.Response.Headers.CacheControl = "no-store";
        const int size = 20;
        var query = database.StudioMessages.AsNoTracking();
        if (cursor.HasValue) { query = query.Where(x => x.Id < cursor.Value); }
        var rows = await query.OrderByDescending(x => x.Id).Take(size + 1).ToListAsync(token);
        sessions.Audit(actor.User.Id, "studio", "messages", "studio_messages_read");
        await database.SaveChangesAsync(token);
        return Results.Ok(new { items = rows.Take(size), nextCursor = rows.Count > size ? rows[size - 1].Id.ToString() : null });
    }
}

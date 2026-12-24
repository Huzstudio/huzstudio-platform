using System.Text.Json;
using Huzstudio.Platform.Hosting;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Huzstudio.Platform.Identity.PublicApi;

/// <summary>Operator mail templates, consent overview, account consent toggle and one-click unsubscribe.</summary>
internal static class MailTemplateEndpoints
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    internal static void MapMailTemplates(this WebApplication app, ManagementAssertion assertions)
    {
        app.MapGet("/internal/admin/v1/mail/templates", async (HttpContext context, PublicIdentityDbContext database) =>
        {
            if (await PublicUserManagementEndpoints.ActorAsync(assertions, context, "public-mail.read", []) is null) { return Results.Unauthorized(); }
            return Results.Ok(await database.MailTemplates.AsNoTracking().OrderBy(row => row.Name).Take(200)
                .Select(row => new { row.Id, row.Name, row.Subject, row.Body, row.Category, row.UpdatedAt, row.UpdatedBy, version = row.Version.ToString("N") }).ToArrayAsync(context.RequestAborted));
        });
        app.MapGet("/internal/admin/v1/mail/templates/{id:guid}", async (Guid id, HttpContext context, PublicIdentityDbContext database) =>
        {
            if (await PublicUserManagementEndpoints.ActorAsync(assertions, context, "public-mail.read", []) is null) { return Results.Unauthorized(); }
            var row = await database.MailTemplates.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, context.RequestAborted);
            if (row is null) { return Results.NotFound(); }
            context.Response.Headers.ETag = "\"" + row.Version.ToString("N") + "\"";
            return Results.Ok(new { row.Id, row.Name, row.Subject, row.Body, row.Category, row.UpdatedAt, row.UpdatedBy, version = row.Version.ToString("N") });
        });
        app.MapMethods("/internal/admin/v1/mail/templates/{id:guid?}", ["POST", "PUT", "DELETE"], async (Guid? id, HttpContext context, PublicIdentityDbContext database) =>
        {
            using var memory = new MemoryStream(); await context.Request.Body.CopyToAsync(memory, context.RequestAborted); byte[] body = memory.ToArray();
            string? actor = await PublicUserManagementEndpoints.ActorAsync(assertions, context, "public-mail.templates", body);
            if (actor is null) { return Results.Unauthorized(); }
            string method = context.Request.Method; var token = context.RequestAborted;
            if (method == "POST" != (id is null)) { return Results.NotFound(); }
            MailTemplateRequest? request = null;
            if (method != "DELETE")
            {
                try { request = JsonSerializer.Deserialize<MailTemplateRequest>(body, Json); } catch (JsonException) { return Results.BadRequest(); }
                if (request is null || !request.Valid) { return Results.BadRequest(); }
            }
            MailTemplate? row = null;
            if (id is not null)
            {
                row = await database.MailTemplates.SingleOrDefaultAsync(item => item.Id == id, token);
                if (row is null) { return Results.NotFound(); }
                if (!context.Request.Headers.ContainsKey("If-Match")) { return Results.StatusCode(428); }
                if (context.Request.Headers.IfMatch.ToString() != "\"" + row.Version.ToString("N") + "\"") { return Results.StatusCode(412); }
            }
            else if (await database.MailTemplates.CountAsync(token) >= 200) { return Results.Conflict(); }
            if (method == "DELETE") { database.MailTemplates.Remove(row!); }
            else
            {
                row ??= database.MailTemplates.Add(new()).Entity;
                row.Name = request!.Name!.Trim(); row.Subject = request.Subject!.Trim(); row.Body = request.Body!.Trim(); row.Category = request.Category!;
                row.UpdatedBy = actor; row.UpdatedAt = DateTimeOffset.UtcNow; row.Version = Guid.NewGuid();
            }
            database.ManagementAudit.Add(new() { ActorId = actor, UserId = (row?.Id ?? id!.Value).ToString(), Action = "mail_template_" + method.ToLowerInvariant() });
            try { await database.SaveChangesAsync(token); }
            catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }) { return Results.Conflict(); }
            catch (DbUpdateConcurrencyException) { return Results.StatusCode(412); }
            if (method == "DELETE") { return Results.NoContent(); }
            context.Response.Headers.ETag = "\"" + row!.Version.ToString("N") + "\"";
            return method == "POST" ? Results.Json(new { id = row.Id }, statusCode: 201) : Results.NoContent();
        });
        app.MapGet("/internal/admin/v1/mail/preferences", async (HttpContext context, PublicIdentityDbContext database) =>
        {
            if (await PublicUserManagementEndpoints.ActorAsync(assertions, context, "public-mail.read", []) is null) { return Results.Unauthorized(); }
            var token = context.RequestAborted; var since = DateTimeOffset.UtcNow.AddDays(-30);
            return Results.Ok(new
            {
                optedIn = await database.MailPreferences.CountAsync(row => row.MarketingOptIn, token),
                optedOut = await database.MailPreferences.CountAsync(row => !row.MarketingOptIn, token),
                unsubscribedLast30Days = await database.MailPreferences.CountAsync(row => !row.MarketingOptIn && row.Source == "unsubscribe" && row.UpdatedAt >= since, token),
                eligibleUsers = await database.Users.CountAsync(row => row.EmailConfirmed && !row.Disabled, token),
                placeholders = MailTemplateRenderer.Placeholders
            });
        });
        app.MapGet("/auth/v1/mail/preferences", async (HttpContext context, PublicSessionService sessions, PublicIdentityDbContext database) =>
        {
            var user = await sessions.CallerAsync(context, "huzstudio.account"); if (user is null) { return Results.Unauthorized(); }
            var row = await database.MailPreferences.AsNoTracking().SingleOrDefaultAsync(item => item.UserId == user.Id, context.RequestAborted);
            return Results.Ok(new { marketingOptIn = row?.MarketingOptIn == true, updatedAt = row?.UpdatedAt });
        });
        app.MapPut("/auth/v1/mail/preferences", async (HttpContext context, PublicSessionService sessions, PublicIdentityDbContext database) =>
        {
            if (!context.Request.Headers.ContainsKey("Authorization"))
            {
                try { await context.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(context); }
                catch (AntiforgeryValidationException) { return Results.BadRequest(); }
            }
            var user = await sessions.CallerAsync(context, "huzstudio.account"); if (user is null) { return Results.Unauthorized(); }
            bool optIn;
            try { using var json = await JsonDocument.ParseAsync(context.Request.Body, cancellationToken: context.RequestAborted); optIn = json.RootElement.GetProperty("marketingOptIn").GetBoolean(); }
            catch (Exception error) when (error is JsonException or KeyNotFoundException or InvalidOperationException) { return Results.BadRequest(); }
            await SetAsync(database, user.Id, optIn, "account", context.RequestAborted);
            return Results.NoContent();
        });
        app.MapGet("/auth/v1/mail/unsubscribe", (string? token, MailUnsubscribeTokens tokens) =>
        {
            // GET never changes consent (link scanners prefetch); it renders a confirmation form that POSTs back.
            string? user = tokens.Read(token);
            string html = user is null
                ? "<!doctype html><html lang=\"tr\"><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width\"><title>Huzstudio</title><body style=\"font-family:system-ui;max-width:32rem;margin:4rem auto;padding:0 1rem\"><h1>Bağlantı geçersiz</h1><p>Bu abonelikten çıkma bağlantısının süresi dolmuş veya bağlantı hatalı. Tercihinizi Huzstudio hesabınızdan değiştirebilirsiniz.</p></body></html>"
                : "<!doctype html><html lang=\"tr\"><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width\"><title>Huzstudio</title><body style=\"font-family:system-ui;max-width:32rem;margin:4rem auto;padding:0 1rem\"><h1>Pazarlama e-postaları</h1><p>Huzstudio pazarlama e-postalarını artık almak istemiyorsanız onaylayın. Hesap ve güvenlik e-postaları gönderilmeye devam eder.</p><form method=\"post\" action=\"/auth/v1/mail/unsubscribe?token=" + Uri.EscapeDataString(token!) + "\"><button type=\"submit\" style=\"padding:.6rem 1rem\">Abonelikten çık</button></form></body></html>";
            return Results.Content(html, "text/html; charset=utf-8", statusCode: user is null ? 400 : 200);
        });
        app.MapPost("/auth/v1/mail/unsubscribe", async (string? token, MailUnsubscribeTokens tokens, PublicIdentityDbContext database, HttpContext context) =>
        {
            // Supports RFC 8058 one-click (List-Unsubscribe-Post) and the confirmation form; the token alone authorizes withdrawal of consent.
            string? user = tokens.Read(token);
            if (user is null || !await database.Users.AnyAsync(row => row.Id == user, context.RequestAborted)) { return Results.Content("<!doctype html><meta charset=\"utf-8\"><p>Bağlantı geçersiz.</p>", "text/html; charset=utf-8", statusCode: 400); }
            await SetAsync(database, user, false, "unsubscribe", context.RequestAborted);
            return Results.Content("<!doctype html><html lang=\"tr\"><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width\"><title>Huzstudio</title><body style=\"font-family:system-ui;max-width:32rem;margin:4rem auto;padding:0 1rem\"><h1>Abonelikten çıktınız</h1><p>Artık Huzstudio pazarlama e-postaları almayacaksınız. Tercihinizi hesabınızdan yeniden açabilirsiniz.</p></body></html>", "text/html; charset=utf-8");
        }).DisableAntiforgery();
    }
    private static async Task SetAsync(PublicIdentityDbContext database, string userId, bool optIn, string source, CancellationToken token)
    {
        var row = await database.MailPreferences.SingleOrDefaultAsync(item => item.UserId == userId, token);
        if (row is null) { row = new() { UserId = userId }; database.MailPreferences.Add(row); }
        row.MarketingOptIn = optIn; row.Source = source; row.UpdatedAt = DateTimeOffset.UtcNow;
        database.AuditEvents.Add(new() { UserId = userId, Event = optIn ? "marketing_opt_in" : "marketing_opt_out" });
        await database.SaveChangesAsync(token);
    }
}

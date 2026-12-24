using System.Security.Cryptography;
using System.Text.Json;
using Huzstudio.Platform.Hosting;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
namespace Huzstudio.Platform.Identity.PublicApi;

internal static class MailManagementEndpoints
{
    internal static void MapMailManagement(this WebApplication app, ManagementAssertion assertions)
    {
        var protector = app.Services.GetRequiredService<IDataProtectionProvider>().CreateProtector("Huzstudio.Public.Mail.Cursor.v1");
        app.MapGet("/internal/admin/v1/mail/messages", async (HttpContext context, PublicIdentityDbContext database) =>
        {
            string? actor = await PublicUserManagementEndpoints.ActorAsync(assertions, context, "public-mail.read", []);
            if (actor is null) { return Results.Unauthorized(); }
            var q = context.Request.Query; string status = q["status"].ToString(), purpose = q["purpose"].ToString(), search = q["search"].ToString().Trim(), userId = q["userId"].ToString();
            if (userId.Length > 0 && !Guid.TryParseExact(userId, "D", out _)) { return Results.BadRequest(); }
            int size = 25; if (q.ContainsKey("pageSize") && !int.TryParse(q["pageSize"], out size)) { return Results.BadRequest(); }
            if (size is < 1 or > 100 || search.Length > 100 || search.Any(char.IsControl) || status is not ("" or "queued" or "retrying" or "accepted" or "failed" or "expired" or "cancelled") || purpose is not ("" or "manual" or "confirmation" or "password-reset" or "email-change")) { return Results.BadRequest(); }
            string filter = status + "|" + purpose + "|" + search + "|" + userId;
            var query = database.MailMessages.AsNoTracking().AsQueryable();
            if (status.Length > 0) { query = query.Where(row => row.Status == status); }
            if (purpose.Length > 0) { query = query.Where(row => row.Purpose == purpose); }
            if (search.Length > 0) { query = query.Where(row => row.Recipient.StartsWith(search)); }
            if (userId.Length > 0) { query = query.Where(row => row.UserId == userId); }
            string cursor = q["cursor"].ToString();
            if (cursor.Length > 0)
            {
                if (cursor.Length > 4096) { return Results.BadRequest(); }
                MailCursor? after;
                try { after = JsonSerializer.Deserialize<MailCursor>(protector.Unprotect(cursor)); }
                catch (Exception error) when (error is CryptographicException or JsonException or FormatException) { return Results.BadRequest(); }
                if (after is null || after.Actor != actor || after.Filter != filter || after.ExpiresAt <= DateTimeOffset.UtcNow) { return Results.BadRequest(); }
                query = query.Where(row => row.CreatedAt < after.CreatedAt || row.CreatedAt == after.CreatedAt && row.Id.CompareTo(after.Id) < 0);
            }
            var rows = await query.OrderByDescending(row => row.CreatedAt).ThenByDescending(row => row.Id).Take(size + 1).ToArrayAsync(context.RequestAborted);
            string? next = rows.Length > size ? protector.Protect(JsonSerializer.Serialize(new MailCursor(actor, filter, rows[size - 1].CreatedAt, rows[size - 1].Id, DateTimeOffset.UtcNow.AddMinutes(15)))) : null;
            return Results.Ok(new { items = rows.Take(size).Select(View), nextCursor = next });
        });
        app.MapGet("/internal/admin/v1/mail/overview", async (HttpContext context, PublicIdentityDbContext database, IConfiguration configuration) =>
        {
            if (await PublicUserManagementEndpoints.ActorAsync(assertions, context, "public-mail.read", []) is null) { return Results.Unauthorized(); }
            var since = DateTimeOffset.UtcNow.AddDays(-1);
            var counts = await database.MailMessages.Where(row => row.CreatedAt >= since).GroupBy(row => row.Status).Select(group => new { status = group.Key, count = group.Count() }).ToArrayAsync(context.RequestAborted);
            return Results.Ok(new { counts, transport = configuration["Delivery:Mode"] ?? "Local", retentionDays = 90, automaticPurposes = new[] { "confirmation", "password-reset", "email-change" } });
        });
        app.MapPost("/internal/admin/v1/mail/messages", async (HttpContext context, PublicIdentityDbContext database, MailProtection protection, MailUnsubscribeTokens unsubscribe, IConfiguration configuration) =>
        {
            using var memory = new MemoryStream(); await context.Request.Body.CopyToAsync(memory, context.RequestAborted); byte[] body = memory.ToArray();
            string? actor = await PublicUserManagementEndpoints.ActorAsync(assertions, context, "public-mail.send", body);
            if (actor is null) { return Results.Unauthorized(); }
            MailSendRequest? request;
            try { request = JsonSerializer.Deserialize<MailSendRequest>(body, new JsonSerializerOptions(JsonSerializerDefaults.Web)); }
            catch (JsonException) { return Results.BadRequest(); }
            var now = DateTimeOffset.UtcNow; var token = context.RequestAborted;
            // "segment" is produced only by the admin host after resolving a Dine audience; it may carry up to 1000 ids.
            int idLimit = request?.Audience == "segment" ? 1000 : 100;
            if (request is null || request.RequestId == Guid.Empty || request.UserIds is null || request.UserIds.Length > idLimit
                || request.Audience is not ("selected" or "verified" or "segment") || request.Audience is "selected" or "segment" && (request.UserIds.Length == 0 || request.UserIds.Any(id => !Guid.TryParse(id, out _)))
                || request.Audience == "verified" && request.UserIds.Length != 0 || request.ScheduledAt is { } date && date > now.AddDays(30) || request.Category is not (null or "operational" or "marketing")) { return Results.BadRequest(); }
            MailTemplate? template = null;
            if (request.TemplateId is { } templateId)
            {
                if (!string.IsNullOrEmpty(request.Subject) || !string.IsNullOrEmpty(request.Body)) { return Results.BadRequest(); }
                template = await database.MailTemplates.AsNoTracking().SingleOrDefaultAsync(row => row.Id == templateId, token);
                if (template is null) { return Results.Conflict(); }
            }
            else if (string.IsNullOrWhiteSpace(request.Subject) || request.Subject.Length > 200 || request.Subject.Any(char.IsControl) || string.IsNullOrWhiteSpace(request.Body) || request.Body.Length > 8000) { return Results.BadRequest(); }
            string subject = (template?.Subject ?? request.Subject!).Trim(), text = (template?.Body ?? request.Body!).Trim();
            string category = request.Category ?? template?.Category ?? "operational";
            string? issuer = configuration["PublicAuth:Issuer"];
            if (category == "marketing" && string.IsNullOrWhiteSpace(issuer)) { return Results.StatusCode(503); }
            string hash = Convert.ToHexString(SHA256.HashData(body));
            await using var transaction = await database.Database.BeginTransactionAsync(token);
            await database.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(708425190)", token);
            var existing = await database.MailMessages.FirstOrDefaultAsync(row => row.BatchId == request.RequestId, token);
            if (existing is not null)
            {
                if (existing.RequestHash != hash || existing.ActorId != actor) { return Results.Conflict(); }
                return Results.Ok(new { batchId = request.RequestId, queued = await database.MailMessages.CountAsync(row => row.BatchId == request.RequestId, token) });
            }
            if (request.ScheduledAt < now.AddMinutes(-1)) { return Results.BadRequest(); }
            // Only existing active, verified public users; each envelope has exactly one recipient.
            var users = database.Users.Where(user => user.EmailConfirmed && !user.Disabled && user.Email != null);
            if (request.Audience is "selected" or "segment") { users = users.Where(user => request.UserIds.Contains(user.Id)); }
            // Commercial e-mail requires explicit, recorded opt-in; absence of a preference row means no consent.
            if (category == "marketing") { users = users.Where(user => database.MailPreferences.Any(preference => preference.UserId == user.Id && preference.MarketingOptIn)); }
            var recipients = await (from user in users
                                    join profile in database.Profiles on user.Id equals profile.UserId into profiles
                                    from profile in profiles.DefaultIfEmpty()
                                    orderby user.Id
                                    select new { user.Id, user.Email, FirstName = profile == null ? "" : profile.FirstName, LastName = profile == null ? "" : profile.LastName }).Take(1001).ToArrayAsync(token);
            if (recipients.Length == 0 || recipients.Length > 1000 || request.Audience == "selected" && recipients.Length != request.UserIds.Distinct().Count()) { return Results.Conflict(); }
            if (await database.MailMessages.CountAsync(row => row.ActorId == actor && row.CreatedAt > now.AddHours(-1), token) + recipients.Length > 2000) { context.Response.Headers.RetryAfter = "3600"; return Results.StatusCode(429); }
            var scheduled = request.ScheduledAt ?? now;
            bool personalized = MailTemplateRenderer.Placeholders.Any(placeholder => subject.Contains(placeholder, StringComparison.Ordinal) || text.Contains(placeholder, StringComparison.Ordinal));
            string? shared = personalized || category == "marketing" ? null : protection.Protect(text);
            foreach (var recipient in recipients)
            {
                string content = MailTemplateRenderer.Render(text, recipient.FirstName, recipient.LastName, recipient.Email!);
                if (category == "marketing")
                {
                    content += "\n\n—\nBu e-postayı Huzstudio hesabınızdaki pazarlama izni nedeniyle aldınız. Almak istemiyorsanız: "
                        + new Uri(new Uri(issuer!), "auth/v1/mail/unsubscribe").AbsoluteUri + "?token=" + Uri.EscapeDataString(unsubscribe.Issue(recipient.Id));
                }
                string rendered = MailTemplateRenderer.Render(subject, recipient.FirstName, recipient.LastName, recipient.Email!);
                database.MailMessages.Add(new()
                {
                    Id = Guid.NewGuid(),
                    BatchId = request.RequestId,
                    RequestHash = hash,
                    UserId = recipient.Id,
                    Recipient = recipient.Email!,
                    Subject = rendered.Length > 200 ? rendered[..200] : rendered,
                    Category = category,
                    ProtectedBody = shared ?? protection.Protect(content),
                    ActorId = actor,
                    CreatedAt = now,
                    NextAttemptAt = scheduled,
                    ExpiresAt = scheduled.AddHours(20)
                });
            }
            database.ManagementAudit.Add(new() { ActorId = actor, UserId = request.RequestId.ToString(), Action = category == "marketing" ? "mail_marketing_batch_queued" : "mail_batch_queued" });
            await database.SaveChangesAsync(token); await transaction.CommitAsync(token);
            return Results.Json(new { batchId = request.RequestId, queued = recipients.Length }, statusCode: 202);
        });
        app.MapMailTemplates(assertions);
        foreach (string action in new[] { "retry", "cancel" })
        {
            string operation = action;
            app.MapPost("/internal/admin/v1/mail/messages/{id:guid}/" + operation, async (Guid id, HttpContext context, PublicIdentityDbContext database) =>
            {
                if (await PublicUserManagementEndpoints.ActorAsync(assertions, context, "public-mail.manage", []) is not { } actor) { return Results.Unauthorized(); }
                var token = context.RequestAborted;
                await using var transaction = await database.Database.BeginTransactionAsync(token);
                var row = await database.MailMessages.FromSqlInterpolated($"SELECT * FROM \"MailMessages\" WHERE \"Id\" = {id} FOR UPDATE").SingleOrDefaultAsync(token);
                if (row is null) { return Results.NotFound(); }
                if (!context.Request.Headers.ContainsKey("If-Match")) { return Results.StatusCode(428); }
                if (context.Request.Headers.IfMatch.ToString() != "\"" + row.Version + "\"") { return Results.StatusCode(412); }
                if (row.Purpose != "manual" || row.ExpiresAt <= DateTimeOffset.UtcNow || row.ProtectedBody is null
                    || (operation == "retry" ? row.Status != "failed" : row.Status is not ("queued" or "retrying" or "failed"))) { return Results.Conflict(); }
                if (operation == "retry") { row.Status = "queued"; row.Attempts = 0; row.NextAttemptAt = DateTimeOffset.UtcNow; row.LastError = null; }
                else { row.Status = "cancelled"; row.ProtectedBody = null; }
                row.Version = Guid.NewGuid();
                database.ManagementAudit.Add(new() { ActorId = actor, UserId = id.ToString(), Action = "mail_" + operation });
                await database.SaveChangesAsync(token); await transaction.CommitAsync(token); return Results.NoContent();
            });
        }
    }
    private static object View(MailMessage row) => new { row.Id, row.BatchId, row.UserId, row.Recipient, row.Subject, row.Purpose, row.Category, row.Status, row.Attempts, row.CreatedAt, row.NextAttemptAt, row.ExpiresAt, row.AcceptedAt, row.LastError, row.Version, canManage = row.Purpose == "manual" && row.ProtectedBody != null && row.ExpiresAt > DateTimeOffset.UtcNow };
}

using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.AdminApi;

/// <summary>Payment reminder runs for Dine organizations with past-due/unpaid subscriptions; one reminder per organization per interval.</summary>
internal sealed class AdminDunningService(AdminIdentityDbContext database, AdminDineClient dine, PublicDirectoryClient directory, AdminSessionService sessions, TimeProvider clock)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    internal async Task<(AdminDunningSettings Settings, AdminSetting? Row)> SettingsAsync(CancellationToken token)
    {
        var row = await database.Settings.SingleOrDefaultAsync(item => item.Key == AdminDunningSettings.Key, token);
        return (row is null ? AdminDunningSettings.Default : JsonSerializer.Deserialize<AdminDunningSettings>(row.Value, Json) ?? AdminDunningSettings.Default, row);
    }
    /// <summary>Sends reminders as the administrator who last configured dunning so every message stays attributable.</summary>
    internal async Task<(int Status, int Organizations, int Recipients)> RunAsync(string actor, AdminDunningSettings settings, CancellationToken token)
    {
        if (settings.TemplateId is null) { return (409, 0, 0); }
        var reply = await dine.GetAsync(actor, "/internal/admin/v1/dine/segments/dine_payment_attention", token);
        if (!reply.Ok || reply.Json!["organizationIds"] is not JsonArray ids) { return (503, 0, 0); }
        var now = clock.GetUtcNow(); var cutoff = now.AddDays(-settings.IntervalDays);
        var candidates = ids.Select(node => Guid.Parse(node!.GetValue<string>())).ToArray();
        var recent = await database.DunningRecords.AsNoTracking().Where(row => candidates.Contains(row.OrganizationId) && row.LastSentAt > cutoff).Select(row => row.OrganizationId).ToArrayAsync(token);
        var due = candidates.Except(recent).Take(200).ToArray();
        if (due.Length == 0) { return (200, 0, 0); }
        var users = new HashSet<string>(StringComparer.Ordinal);
        foreach (var chunk in due.Chunk(25))
        {
            var owners = AdminServiceReply.From(await directory.SendAsync(actor, "platform-billing-owners.read", HttpMethod.Get, "/internal/admin/v1/platform/billing-owners?ids=" + string.Join(',', chunk), null, null, null, token));
            if (!owners.Ok || owners.Json!["items"] is not JsonArray items) { return (503, 0, 0); }
            foreach (var item in items) { foreach (var id in item!["userIds"]!.AsArray()) { users.Add(id!.GetValue<string>()); } }
        }
        if (users.Count == 0) { return (200, due.Length, 0); }
        // Deterministic request id per day keeps a retried run idempotent at the mail owner.
        var requestId = new Guid(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes("dunning:" + now.ToString("yyyy-MM-dd") + ":" + string.Join(',', due.Order())))[..16]);
        var body = new JsonObject
        {
            ["requestId"] = requestId,
            ["subject"] = null,
            ["body"] = null,
            ["audience"] = "segment",
            ["userIds"] = new JsonArray(users.Take(1000).Select(id => (JsonNode?)id).ToArray()),
            ["scheduledAt"] = null,
            ["templateId"] = settings.TemplateId,
            ["category"] = "operational"
        };
        var result = await directory.SendAsync(actor, "public-mail.send", HttpMethod.Post, "/internal/admin/v1/mail/messages", Encoding.UTF8.GetBytes(body.ToJsonString()), null, null, token);
        if (result is IStatusCodeHttpResult { StatusCode: >= 400 }) { sessions.Audit(actor, "dine_billing", null, "dunning_run", "unavailable"); await database.SaveChangesAsync(token); return (503, due.Length, 0); }
        foreach (var organization in due)
        {
            var record = await database.DunningRecords.SingleOrDefaultAsync(row => row.OrganizationId == organization, token);
            if (record is null) { database.DunningRecords.Add(new() { OrganizationId = organization, LastSentAt = now, Count = 1 }); }
            else { record.LastSentAt = now; record.Count++; }
        }
        sessions.Audit(actor, "dine_billing", null, "dunning_run");
        await database.SaveChangesAsync(token);
        return (200, due.Length, users.Count);
    }
}

using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.AdminApi;

/// <summary>
/// Cross-service summary and "needs attention" list. Every section reports available/unavailable/forbidden;
/// an unreachable service is never rendered as zero.
/// </summary>
internal static class AdminPlatformOverviewEndpoints
{
    private static readonly string[] Services = ["huzstudio-platform-api", "huzstudio-identity-public", "huzstudio-identity-admin"];
    internal static void MapAdminPlatformOverview(this WebApplication app)
    {
        app.MapGet("/admin/v1/overview/platform", async (HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, PublicDirectoryClient directory, AdminDineClient dine, OperationsQueryClient operations, TimeProvider clock) =>
        {
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            var token = context.RequestAborted; var p = actor.Permissions; var now = clock.GetUtcNow();
            var result = new JsonObject(); var attention = new JsonArray();
            void Add(string severity, string code, string title, int count, string href) { if (count > 0) { attention.Add(new JsonObject { ["severity"] = severity, ["code"] = code, ["title"] = title, ["count"] = count, ["href"] = href }); } }
            if (p.Contains(AdminPermissions.PublicUsersRead))
            {
                var users = AdminServiceReply.From(await directory.SendAsync(actor.User.Id, "public-users.stats", HttpMethod.Get, "/internal/admin/v1/users/stats", null, null, null, token));
                result["users"] = Section(users);
                if (users.Ok) { Add("info", "deletion_scheduled", "Silinmesi planlanan genel hesap", Int(users.Json, "deletionScheduled"), "/users?state=deletion"); }
            }
            else { result["users"] = Forbidden(); }
            if (p.Contains(AdminPermissions.DineRead))
            {
                var stats = await dine.GetAsync(actor.User.Id, "/internal/admin/v1/dine/stats?days=30", token);
                result["dine"] = Section(stats);
                if (stats.Ok && stats.Json!["issues"] is JsonObject issues)
                {
                    Add("warning", "payment_attention", "Ödemesi gecikmiş veya ödenmemiş Dine işletmesi", Int(issues, "payment_attention"), "/billing/subscriptions?status=past_due");
                    Add("warning", "custom_domain_pending", "Doğrulama bekleyen özel domain", Int(issues, "custom_domain_pending"), "/dine/issues");
                    Add("critical", "tls_expiring", "TLS sertifikası 14 gün içinde dolacak domain", Int(issues, "tls_expiring"), "/dine/issues");
                    Add("critical", "domain_unreachable", "Erişilemeyen yayın domaini", Int(issues, "domain_unreachable"), "/dine/issues");
                }
            }
            else { result["dine"] = Forbidden(); }
            if (p.Contains(AdminPermissions.DineBillingRead))
            {
                var billing = await dine.GetAsync(actor.User.Id, "/internal/admin/v1/dine/billing/settings", token);
                result["billing"] = Section(billing);
                if (billing.Ok)
                {
                    Add("critical", "failed_webhooks", "Son 24 saatte başarısız ödeme webhook'u", Int(billing.Json, "failedWebhooksLast24Hours"), "/billing/settings");
                    Add("warning", "pending_billing_commands", "Sonucu bekleyen ödeme komutu", Int(billing.Json, "pendingCommands"), "/billing/subscriptions");
                }
            }
            else { result["billing"] = Forbidden(); }
            if (p.Contains(AdminPermissions.MailRead))
            {
                var mail = AdminServiceReply.From(await directory.SendAsync(actor.User.Id, "public-mail.read", HttpMethod.Get, "/internal/admin/v1/mail/overview", null, null, null, token));
                result["mail"] = Section(mail);
                if (mail.Ok && mail.Json!["counts"] is JsonArray counts)
                { Add("warning", "failed_mail", "Son 24 saatte gönderilemeyen mail", counts.Where(row => row!["status"]?.GetValue<string>() == "failed").Sum(row => row!["count"]!.GetValue<int>()), "/mail?status=failed"); }
            }
            else { result["mail"] = Forbidden(); }
            if (p.Contains(AdminPermissions.OperationsRead))
            {
                var firing = new JsonArray(); bool complete = true;
                foreach (string service in Services)
                {
                    var alerts = await operations.AlertsAsync(service, token);
                    if (alerts is null) { complete = false; continue; }
                    foreach (var alert in alerts.Where(item => item.State == "firing")) { firing.Add(new JsonObject { ["name"] = alert.Name, ["service"] = service, ["severity"] = alert.Severity, ["summary"] = alert.Summary }); }
                }
                result["alerts"] = new JsonObject { ["state"] = complete ? "available" : "unavailable", ["firing"] = firing };
                Add("critical", "alerts_firing", "Tetiklenmiş operasyon uyarısı", firing.Count, "/operations");
            }
            else { result["alerts"] = Forbidden(); }
            if (p.Contains(AdminPermissions.ApprovalsDecide))
            {
                string me = actor.User.Id;
                int pending = await database.Approvals.CountAsync(row => row.Status == "pending" && row.ExpiresAt > now && row.RequestedBy != me, token);
                result["approvals"] = new JsonObject { ["state"] = "available", ["pending"] = pending };
                Add("warning", "approvals_pending", "Onayınızı bekleyen işlem", pending, "/approvals");
            }
            if (p.Contains(AdminPermissions.TicketsRead))
            {
                int open = await database.Tickets.CountAsync(row => row.Status == "open" || row.Status == "pending", token);
                int overdue = await database.Tickets.CountAsync(row => row.DueAt < now && (row.Status == "open" || row.Status == "pending"), token);
                result["tickets"] = new JsonObject { ["state"] = "available", ["open"] = open, ["overdue"] = overdue };
                Add("warning", "tickets_overdue", "SLA süresi geçmiş destek talebi", overdue, "/tickets?overdue=true");
            }
            result["attention"] = attention;
            result["checkedAt"] = now;
            sessions.Audit(actor.User.Id, "overview", null, "platform_overview_read"); await database.SaveChangesAsync(token);
            context.Response.Headers.CacheControl = "no-store";
            return Results.Ok(result);
        }).RequireAuthorization(AdminPermissions.OverviewRead);
    }
    private static int Int(JsonNode? node, string key) => node?[key] is JsonValue value && value.TryGetValue<int>(out int number) ? number : 0;
    private static JsonObject Section(AdminServiceReply reply) => reply.Ok ? new JsonObject { ["state"] = "available", ["data"] = reply.Json!.DeepClone() } : new JsonObject { ["state"] = "unavailable" };
    private static JsonObject Forbidden() => new() { ["state"] = "forbidden" };
}

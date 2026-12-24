using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.AdminApi;

/// <summary>
/// Polls Prometheus rule states through the read-only Grafana proxy and notifies opted-in operators on firing/resolved transitions.
/// Missing telemetry is never interpreted as "resolved"; a failed read leaves stored state untouched.
/// </summary>
internal sealed class AdminAlertNotificationWorker(IServiceScopeFactory scopes, IConfiguration configuration, ILogger<AdminAlertNotificationWorker> logger, TimeProvider clock) : BackgroundService
{
    private static readonly string[] Services = ["huzstudio-platform-api", "huzstudio-identity-public", "huzstudio-identity-admin"];
    private static readonly TimeSpan Repeat = TimeSpan.FromMinutes(30);
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = TimeSpan.FromSeconds(60);
            try
            {
                if (string.IsNullOrWhiteSpace(configuration["Operations:GrafanaOrigin"])) { delay = TimeSpan.FromMinutes(5); }
                else { await RunAsync(stoppingToken); }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception) { logger.LogWarning(new EventId(3110, "AlertNotificationDeferred"), "Alert notification deferred."); }
            try { await Task.Delay(delay, stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
        }
    }
    internal async Task RunAsync(CancellationToken token)
    {
        await using var scope = scopes.CreateAsyncScope();
        var queries = scope.ServiceProvider.GetRequiredService<OperationsQueryClient>();
        var database = scope.ServiceProvider.GetRequiredService<AdminIdentityDbContext>();
        var notifier = scope.ServiceProvider.GetRequiredService<AdminNotifier>();
        var delivery = scope.ServiceProvider.GetRequiredService<AdminAlertDelivery>();
        var now = clock.GetUtcNow();
        var changes = new List<(string Key, OperationsAlert Alert, bool Firing)>();
        foreach (string service in Services)
        {
            var alerts = await queries.AlertsAsync(service, token);
            if (alerts is null) { continue; }
            foreach (var alert in alerts)
            {
                string key = service + "/" + alert.Name; bool firing = alert.State == "firing";
                var state = await database.AlertStates.SingleOrDefaultAsync(row => row.Key == key, token);
                if (state is null) { state = new() { Key = key, State = "inactive", ChangedAt = now }; database.AlertStates.Add(state); }
                bool wasFiring = state.State == "firing";
                if (firing != wasFiring)
                {
                    state.State = firing ? "firing" : "inactive"; state.ChangedAt = now;
                    if (!firing || state.NotifiedAt is null || now - state.NotifiedAt > Repeat) { changes.Add((key, alert, firing)); if (firing) { state.NotifiedAt = now; } }
                }
            }
        }
        if (changes.Count == 0) { await database.SaveChangesAsync(token); return; }
        var operators = await notifier.RecipientsAsync(AdminPermissions.OperationsRead, token);
        var optedIn = await database.Preferences.AsNoTracking().Where(row => operators.Contains(row.UserId) && row.Key == AdminWorkspaceEndpoints.AlertEmailKey && row.Value == "on").Select(row => row.UserId).ToArrayAsync(token);
        var emails = await database.Users.AsNoTracking().Where(user => optedIn.Contains(user.Id) && user.Email != null).Select(user => user.Email!).ToArrayAsync(token);
        foreach (var change in changes)
        {
            string title = (change.Firing ? "Uyarı tetiklendi: " : "Uyarı çözüldü: ") + change.Alert.Name + " (" + change.Alert.Service + ")";
            notifier.Notify(operators, change.Firing ? "alert_firing" : "alert_resolved", title, "/operations");
            foreach (string email in emails)
            {
                try
                {
                    using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token); deadline.CancelAfter(TimeSpan.FromSeconds(5));
                    await delivery.SendAsync(Guid.NewGuid(), email, "Huzstudio Operasyon — " + title,
                        title + "\nÖnem: " + change.Alert.Severity + "\nÖzet: " + change.Alert.Summary + "\nZaman (UTC): " + now.ToString("O") +
                        "\nAyrıntılar yönetim panelindeki Operasyon ekranındadır. Bu bildirimi Hesabım → Bildirim tercihleri bölümünden kapatabilirsiniz.", deadline.Token);
                }
                catch (Exception error) when (error is not OperationCanceledException || !token.IsCancellationRequested)
                { logger.LogWarning(new EventId(3111, "AlertEmailDeferred"), "Alert email could not be delivered."); }
            }
        }
        await database.SaveChangesAsync(token);
    }
}

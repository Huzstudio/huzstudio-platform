namespace Huzstudio.Platform.Identity.AdminApi;

/// <summary>Runs the enabled payment-reminder schedule once a day at the configured Istanbul hour.</summary>
internal sealed class AdminDunningWorker(IServiceScopeFactory scopes, ILogger<AdminDunningWorker> logger, TimeProvider clock) : BackgroundService
{
    // Türkiye has used permanent UTC+3 since 2016; a fixed offset avoids depending on tzdata inside the container image.
    private static readonly TimeSpan Istanbul = TimeSpan.FromHours(3);
    private DateOnly? lastRun;
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var service = scope.ServiceProvider.GetRequiredService<AdminDunningService>();
                var (settings, row) = await service.SettingsAsync(stoppingToken);
                var local = clock.GetUtcNow().ToOffset(Istanbul);
                var today = DateOnly.FromDateTime(local.DateTime);
                if (settings.Enabled && row is not null && local.Hour == settings.SendHour && lastRun != today)
                {
                    lastRun = today;
                    await service.RunAsync(row.UpdatedBy, settings, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception) { logger.LogWarning(new EventId(3120, "DunningDeferred"), "Payment reminder run deferred."); }
            try { await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
        }
    }
}

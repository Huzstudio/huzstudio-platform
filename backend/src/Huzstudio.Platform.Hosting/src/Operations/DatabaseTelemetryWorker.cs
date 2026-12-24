using System.Data.Common;
using System.Diagnostics.Metrics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
namespace Huzstudio.Platform.Hosting;

internal sealed class DatabaseTelemetryWorker(IServiceScopeFactory scopes, DatabaseTelemetryRegistration registration) : BackgroundService
{
    private readonly Meter meter = new(RuntimeTelemetryWorker.MeterName);
    private readonly Dictionary<string, double> values = new();
    private readonly object gate = new();
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        foreach (string metric in new[] { "bytes", "connections", "commits", "rollbacks", "deadlocks", "cache_hits", "disk_reads", "sample_timestamp", "available" })
        {
            string key = metric; meter.CreateObservableGauge("huzstudio.database." + metric, () => { lock (gate) { return values.GetValueOrDefault(key, double.NaN); } });
        }
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(15));
        do
        {
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken); deadline.CancelAfter(TimeSpan.FromSeconds(3));
            try
            {
                await using var scope = scopes.CreateAsyncScope(); var connection = registration.ResolveConnection(scope.ServiceProvider);
                await connection.OpenAsync(deadline.Token);
                await using var command = connection.CreateCommand(); command.CommandTimeout = 2;
                // Only aggregate statistics for this service's own database. No SQL text, table/user names or peer DB access.
                command.CommandText = "SELECT pg_database_size(current_database()),numbackends,xact_commit,xact_rollback,deadlocks,blks_hit,blks_read FROM pg_stat_database WHERE datname=current_database()";
                await using var reader = await command.ExecuteReaderAsync(deadline.Token);
                if (await reader.ReadAsync(deadline.Token))
                {
                    string[] keys = ["bytes", "connections", "commits", "rollbacks", "deadlocks", "cache_hits", "disk_reads"];
                    lock (gate) { for (int i = 0; i < keys.Length; i++) { values[keys[i]] = Convert.ToDouble(reader.GetValue(i), System.Globalization.CultureInfo.InvariantCulture); } values["available"] = 1; values["sample_timestamp"] = DateTimeOffset.UtcNow.ToUnixTimeSeconds(); }
                }
            }
            catch (Exception error) when (error is DbException or OperationCanceledException or InvalidOperationException) { lock (gate) { foreach (string key in values.Keys.ToArray()) { values[key] = double.NaN; } values["available"] = 0; } }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
    public override void Dispose() { meter.Dispose(); base.Dispose(); }
}

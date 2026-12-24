using System.Diagnostics;
using System.Diagnostics.Metrics;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
namespace Huzstudio.Platform.Hosting;

internal sealed class RuntimeTelemetryWorker(HealthCheckService health, IHostApplicationLifetime lifetime) : BackgroundService
{
    internal const string MeterName = "Huzstudio.Platform.Resources";
    private readonly Meter meter = new(MeterName);
    private double cpu = double.NaN; private long memory; private double ready = double.NaN; private double sampled;
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        meter.CreateObservableGauge("huzstudio.process.cpu.ratio", () => cpu);
        meter.CreateObservableGauge("huzstudio.process.memory.bytes", () => memory, "By");
        meter.CreateObservableGauge("huzstudio.process.sample.timestamp", () => sampled, "s");
        meter.CreateObservableGauge("huzstudio.service.ready", () => ready);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var registration = lifetime.ApplicationStarted.Register(() => started.TrySetResult());
        if (lifetime.ApplicationStarted.IsCancellationRequested) { started.TrySetResult(); }
        await started.Task.WaitAsync(stoppingToken);
        using var process = Process.GetCurrentProcess();
        var previousCpu = process.TotalProcessorTime; long previous = Stopwatch.GetTimestamp();
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));
        do
        {
            process.Refresh(); long now = Stopwatch.GetTimestamp(); var current = process.TotalProcessorTime;
            double elapsed = Stopwatch.GetElapsedTime(previous, now).TotalSeconds;
            cpu = elapsed >= 1 ? Math.Clamp((current - previousCpu).TotalSeconds / (elapsed * Environment.ProcessorCount), 0, 1) : double.NaN;
            previous = now; previousCpu = current; memory = process.WorkingSet64; sampled = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken); deadline.CancelAfter(TimeSpan.FromSeconds(3));
            try { ready = (await health.CheckHealthAsync(entry => entry.Tags.Contains("ready"), deadline.Token)).Status == HealthStatus.Healthy ? 1 : 0; }
            catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested) { ready = 0; }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
    public override void Dispose() { meter.Dispose(); base.Dispose(); }
}

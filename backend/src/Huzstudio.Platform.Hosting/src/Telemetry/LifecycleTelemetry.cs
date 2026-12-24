using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Huzstudio.Observability;

namespace Huzstudio.Platform.Hosting;

internal sealed class LifecycleTelemetry(IHostApplicationLifetime lifetime, OperationTelemetry telemetry, ILogger<LifecycleTelemetry> logger) : IHostedService, IDisposable
{
    private CancellationTokenRegistration started;
    private CancellationTokenRegistration stopping;
    public Task StartAsync(CancellationToken cancellationToken)
    {
        started = lifetime.ApplicationStarted.Register(() => Observe("host.started"));
        stopping = lifetime.ApplicationStopping.Register(() => Observe("host.stopping"));
        return Task.CompletedTask;
    }
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    private void Observe(string name)
    {
        using ObservedOperation operation = telemetry.Start(name);
        operation.Complete();
        logger.LogInformation(new EventId(1000, "PlatformLifecycle"), "Platform lifecycle {OperationName}", name);
    }
    public void Dispose()
    {
        started.Dispose();
        stopping.Dispose();
    }
}

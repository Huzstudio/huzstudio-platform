using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Huzstudio.Platform.Api.Tests;

internal sealed class ControlledHealthCheck : IHealthCheck
{
    internal TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int entered;
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        if (Interlocked.Increment(ref entered) == 2) { Entered.TrySetResult(); }
        await Release.Task.WaitAsync(cancellationToken);
        return HealthCheckResult.Healthy();
    }
}

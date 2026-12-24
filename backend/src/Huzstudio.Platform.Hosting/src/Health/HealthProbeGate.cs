namespace Huzstudio.Platform.Hosting;

internal sealed class HealthProbeGate : IDisposable
{
    internal SemaphoreSlim Semaphore { get; } = new(2, 2);
    public void Dispose() => Semaphore.Dispose();
}

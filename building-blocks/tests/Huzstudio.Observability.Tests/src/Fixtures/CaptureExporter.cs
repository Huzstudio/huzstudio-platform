using OpenTelemetry;

namespace Huzstudio.Observability.Tests;

internal sealed class CaptureExporter<T>(Action<T> capture) : BaseExporter<T> where T : class
{
    public override ExportResult Export(in Batch<T> batch)
    {
        foreach (T item in batch)
        {
            capture(item);
        }
        return ExportResult.Success;
    }
}

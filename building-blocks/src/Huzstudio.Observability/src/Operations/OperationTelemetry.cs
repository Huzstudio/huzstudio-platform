using System.Diagnostics;
using System.Diagnostics.Metrics;
using Microsoft.Extensions.Logging;

namespace Huzstudio.Observability;

/// <summary>Creates telemetry only for operations registered at host startup.</summary>
public sealed class OperationTelemetry : IDisposable
{
    /// <summary>The activity source and meter name used by this package.</summary>
    public const string InstrumentationName = "Huzstudio.Observability";

    private readonly HashSet<string> allowedNames;
    private readonly ILogger<OperationTelemetry> logger;
    private readonly ActivitySource source = new(InstrumentationName);
    private readonly Meter meter = new(InstrumentationName);
    private readonly Counter<long> completed;
    private readonly Histogram<double> duration;

    internal OperationTelemetry(HashSet<string> allowedNames, ILogger<OperationTelemetry> logger)
    {
        this.allowedNames = allowedNames;
        this.logger = logger;
        completed = meter.CreateCounter<long>("huzstudio.operation.completed", unit: "{operation}");
        duration = meter.CreateHistogram<double>("huzstudio.operation.duration", unit: "s");
    }

    /// <summary>Starts an allowlisted operation. Dispose it and explicitly mark success or failure.</summary>
    public ObservedOperation Start(string operationName)
    {
        if (operationName is null || !allowedNames.Contains(operationName))
        {
            throw new ArgumentException("The operation is not registered.");
        }

        return new ObservedOperation(this, operationName, source.StartActivity(operationName));
    }

    internal void Record(string name, string outcome, double seconds)
    {
        TagList tags = new() { { "operation.name", name }, { "operation.outcome", outcome } };
        completed.Add(1, tags);
        duration.Record(seconds, tags);
        logger.Log(outcome == "success" ? LogLevel.Information : LogLevel.Warning,
            new EventId(1001, "OperationCompleted"),
            "Operation {OperationName} completed with {Outcome}", name, outcome);
    }

    /// <summary>Releases the activity source and meter. The host owns this singleton's lifetime.</summary>
    public void Dispose()
    {
        source.Dispose();
        meter.Dispose();
    }
}

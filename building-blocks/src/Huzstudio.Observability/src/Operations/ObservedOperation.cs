using System.Diagnostics;

namespace Huzstudio.Observability;

/// <summary>A synchronous activity scope; use in lexical order across await boundaries.</summary>
public sealed class ObservedOperation : IDisposable
{
    private readonly OperationTelemetry owner;
    private readonly string name;
    private readonly Activity? activity;
    private readonly long started = Stopwatch.GetTimestamp();
    private int outcome;
    private int disposed;

    internal ObservedOperation(OperationTelemetry owner, string name, Activity? activity)
    {
        this.owner = owner;
        this.name = name;
        this.activity = activity;
    }

    /// <summary>Marks success. The first terminal result wins; disposal without a result is abandoned.</summary>
    public void Complete() => Interlocked.CompareExchange(ref outcome, 1, 0);

    /// <summary>Marks failure without collecting exception text or other caller data.</summary>
    public void Fail() => Interlocked.CompareExchange(ref outcome, 2, 0);

    /// <summary>Records one completion and releases the activity even when telemetry recording fails.</summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref disposed, 1) != 0)
        {
            return;
        }

        string result = Volatile.Read(ref outcome) switch
        {
            1 => "success",
            2 => "failure",
            _ => "abandoned"
        };
        activity?.SetTag("operation.outcome", result);
        activity?.SetStatus(result == "success" ? ActivityStatusCode.Ok : ActivityStatusCode.Error);
        try
        {
            owner.Record(name, result, Stopwatch.GetElapsedTime(started).TotalSeconds);
        }
        finally
        {
            activity?.Dispose();
        }
    }
}

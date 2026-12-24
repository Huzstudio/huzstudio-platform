using System.Diagnostics;
using Huzstudio.Observability;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Trace;

namespace Huzstudio.Observability.Tests;

internal sealed class TestHost : IDisposable
{
    public List<SpanSnapshot> Spans { get; } = [];
    public List<LogSnapshot> OperationLogs { get; } = [];
    public IHost Host { get; }
    public OperationTelemetry Telemetry => Host.Services.GetRequiredService<OperationTelemetry>();

    public TestHost(bool useDefaultSampler = false)
    {
        HostApplicationBuilder builder = CreateBuilder();
        builder.AddHuzstudioObservability("sample", "0.1.0", "work.run");
        builder.Services.AddOpenTelemetry().WithTracing(tracing =>
        {
            if (!useDefaultSampler)
            {
                tracing.SetSampler(new AlwaysOnSampler());
            }
            tracing.AddProcessor(new SimpleActivityExportProcessor(new CaptureExporter<Activity>(activity =>
                Spans.Add(new(activity.TraceId, activity.SpanId, activity.ParentSpanId,
                    activity.Status, activity.GetTagItem("operation.outcome") as string, activity.TagObjects.ToArray())))));
        });
        builder.Logging.AddOpenTelemetry(logging => logging.AddProcessor(
            new SimpleLogRecordExportProcessor(new CaptureExporter<LogRecord>(record =>
            {
                if (record.CategoryName == typeof(OperationTelemetry).FullName)
                {
                    List<LogRecordScope> scopes = [];
                    record.ForEachScope((scope, state) => state.Add(scope), scopes);
                    OperationLogs.Add(new(record.TraceId, record.SpanId, record.LogLevel,
                        record.Exception is not null, record.Attributes?.ToArray() ?? [], scopes.Count));
                }
            }))));
        Host = builder.Build();
    }

    public void Dispose() => Host.Dispose();

    internal static HostApplicationBuilder CreateBuilder()
    {
        HostApplicationBuilder builder = Microsoft.Extensions.Hosting.Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            EnvironmentName = "Tests"
        });
        builder.Logging.ClearProviders();
        return builder;
    }
}

using System.Data.Common;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Exporter;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;

namespace Huzstudio.Platform.Hosting;

public static class OperationalTelemetryExtensions
{
    public static void AddDatabaseOperationalTelemetry(this WebApplicationBuilder builder, Func<IServiceProvider, DbConnection> connection)
    {
        if (!builder.Configuration.GetValue<bool>("Operations:TelemetryEnabled")) { return; }
        builder.Services.AddSingleton(new DatabaseTelemetryRegistration(connection));
        builder.Services.AddHostedService<DatabaseTelemetryWorker>();
    }
    public static IApplicationBuilder UseOperationalTelemetry(this IApplicationBuilder app)
    {
        if (app.ApplicationServices.GetRequiredService<IConfiguration>().GetValue<bool>("Operations:TelemetryEnabled")) { app.UseMiddleware<OperationalRequestTelemetry>(); }
        return app;
    }
    internal static void AddOperationalTelemetry(this WebApplicationBuilder builder, string serviceName, string serviceVersion)
    {
        if (!builder.Configuration.GetValue<bool>("Operations:TelemetryEnabled")) { return; }
        string? value = builder.Configuration["Operations:OtlpEndpoint"];
        if (!Uri.TryCreate(value, UriKind.Absolute, out var endpoint) || endpoint.UserInfo.Length != 0 || endpoint.Query.Length != 0 || endpoint.Fragment.Length != 0 || endpoint.AbsolutePath != "/"
            || endpoint.Scheme != "https" && !(builder.Environment.IsDevelopment() && endpoint.Scheme == "http" && endpoint.IsLoopback)) { throw new InvalidOperationException("An explicit secure OTLP origin is required (loopback HTTP in Development only)."); }
        builder.Services.AddHostedService<RuntimeTelemetryWorker>();
        builder.Services.AddOpenTelemetry().ConfigureResource(resource => resource.AddService(serviceName, serviceVersion: serviceVersion))
            .WithMetrics(metrics => metrics.AddMeter(OperationalRequestTelemetry.MeterName, RuntimeTelemetryWorker.MeterName, "System.Runtime")
                .AddOtlpExporter((exporter, reader) => { exporter.Endpoint = new(endpoint, "/v1/metrics"); exporter.Protocol = OtlpExportProtocol.HttpProtobuf; exporter.TimeoutMilliseconds = 1000; reader.PeriodicExportingMetricReaderOptions.ExportIntervalMilliseconds = 5000; }));
        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.SetResourceBuilder(ResourceBuilder.CreateEmpty().AddService(serviceName, serviceVersion: serviceVersion));
            logging.IncludeFormattedMessage = true; logging.IncludeScopes = false; logging.ParseStateValues = true;
            logging.AddOtlpExporter(exporter =>
            {
                exporter.Endpoint = new(endpoint, "/v1/logs"); exporter.Protocol = OtlpExportProtocol.HttpProtobuf; exporter.TimeoutMilliseconds = 1000;
                exporter.BatchExportProcessorOptions = new() { MaxQueueSize = 512, MaxExportBatchSize = 128, ScheduledDelayMilliseconds = 1000, ExporterTimeoutMilliseconds = 1000 };
            });
        });
        builder.Logging.AddFilter<OpenTelemetryLoggerProvider>((category, _) => category is "Huzstudio.Platform.Hosting.OperationalRequestTelemetry" or "Huzstudio.Platform.Hosting.LifecycleTelemetry");
    }
}

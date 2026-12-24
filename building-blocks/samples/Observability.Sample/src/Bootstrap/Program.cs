using Huzstudio.Observability;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
builder.Logging.ClearProviders();
builder.AddHuzstudioObservability("huzstudio-sample", "0.1.0", "sample.work");
using IHost host = builder.Build();
await host.StartAsync();
OperationTelemetry telemetry = host.Services.GetRequiredService<OperationTelemetry>();
using (ObservedOperation operation = telemetry.Start("sample.work"))
{
    // Real work would run here. No external destination or exporter is configured.
    operation.Complete();
}
await host.StopAsync();

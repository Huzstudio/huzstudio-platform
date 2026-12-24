using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Logs;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using OpenTelemetry.Metrics;

namespace Huzstudio.Observability;

/// <summary>Registers the shared operation telemetry at the host composition root.</summary>
public static class ObservabilityExtensions
{
    /// <summary>
    /// Registers telemetry for explicitly named operations. No exporter, HTTP instrumentation,
    /// or external destination is enabled. Names must be static configuration, never request data.
    /// </summary>
    public static IHostApplicationBuilder AddHuzstudioObservability(
        this IHostApplicationBuilder builder,
        string serviceName,
        string serviceVersion,
        params string[] operationNames)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ValidateName(serviceName);
        ValidateName(serviceVersion);
        ValidateName(builder.Environment.EnvironmentName);
        ArgumentNullException.ThrowIfNull(operationNames);
        if (operationNames.Length is < 1 or > 64)
        {
            throw new ArgumentException("Register between 1 and 64 static operation names.");
        }

        HashSet<string> allowedNames = new(StringComparer.Ordinal);
        foreach (string name in operationNames)
        {
            ValidateName(name);
            if (!allowedNames.Add(name))
            {
                throw new ArgumentException("Operation names must be unique.");
            }
        }

        if (builder.Services.Any(descriptor => descriptor.ServiceType == typeof(OperationTelemetry)))
        {
            throw new InvalidOperationException("Huzstudio observability is already registered.");
        }

        string environment = builder.Environment.EnvironmentName;
        void ConfigureResource(ResourceBuilder resource) => resource
            .AddService(serviceName, serviceVersion: serviceVersion)
            .AddAttributes([new("deployment.environment.name", environment)]);

        builder.Services.AddSingleton(provider => new OperationTelemetry(
            allowedNames, provider.GetRequiredService<ILogger<OperationTelemetry>>()));
        builder.Services.AddOpenTelemetry()
            .ConfigureResource(ConfigureResource)
            .WithTracing(tracing => tracing
                .AddSource(OperationTelemetry.InstrumentationName)
                .SetSampler(new ParentBasedSampler(new TraceIdRatioBasedSampler(0.1))))
            .WithMetrics(metrics => metrics.AddMeter(OperationTelemetry.InstrumentationName));
        builder.Logging.AddOpenTelemetry(logging =>
        {
            ResourceBuilder resource = ResourceBuilder.CreateEmpty();
            ConfigureResource(resource);
            logging.SetResourceBuilder(resource);
            logging.IncludeFormattedMessage = false;
            logging.IncludeScopes = false;
            logging.ParseStateValues = true;
        });
        return builder;
    }

    private static void ValidateName(string? value)
    {
        if (string.IsNullOrEmpty(value) || value.Length > 64 ||
            value.Any(character => !char.IsAsciiLetterOrDigit(character) && character is not '.' and not '-' and not '_' and not '+'))
        {
            // Never echo rejected input: it may contain credentials or personal data.
            throw new ArgumentException("Telemetry identifiers must contain 1–64 ASCII letters, digits, '.', '-', '_' or '+'.");
        }
    }
}

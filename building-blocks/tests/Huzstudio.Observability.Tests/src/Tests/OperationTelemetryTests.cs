using System.Diagnostics;
using System.Diagnostics.Metrics;
using Huzstudio.Observability;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OpenTelemetry;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Huzstudio.Observability.Tests;

[TestClass]
public sealed class OperationTelemetryTests
{
    [TestMethod]
    public void Missing_identity_is_rejected_without_echoing_input()
    {
        HostApplicationBuilder builder = TestHost.CreateBuilder();
        const string sensitive = "private@example.invalid";
        ArgumentException error = Assert.ThrowsExactly<ArgumentException>(() =>
            builder.AddHuzstudioObservability(sensitive, "0.1.0", "work.run"));
        Assert.IsFalse(error.Message.Contains(sensitive, StringComparison.Ordinal));
    }

    [TestMethod]
    public void Operation_registry_is_bounded_and_unique()
    {
        Assert.ThrowsExactly<ArgumentException>(() =>
            TestHost.CreateBuilder().AddHuzstudioObservability("sample", "0.1.0"));
        Assert.ThrowsExactly<ArgumentException>(() =>
            TestHost.CreateBuilder().AddHuzstudioObservability("sample", "0.1.0", "work.run", "work.run"));
        Assert.ThrowsExactly<ArgumentException>(() =>
            TestHost.CreateBuilder().AddHuzstudioObservability("sample", "0.1.0",
                Enumerable.Range(0, 65).Select(index => $"work.{index}").ToArray()));
    }

    [TestMethod]
    public void Duplicate_registration_is_rejected()
    {
        HostApplicationBuilder builder = TestHost.CreateBuilder();
        builder.AddHuzstudioObservability("sample", "0.1.0", "work.run");
        Assert.ThrowsExactly<InvalidOperationException>(() =>
            builder.AddHuzstudioObservability("sample", "0.1.0", "work.run"));
    }

    [TestMethod]
    public async Task Unregistered_operation_is_rejected_without_echoing_input()
    {
        using TestHost fixture = new();
        await fixture.Host.StartAsync();
        const string sensitive = "customer@example.invalid";
        ArgumentException error = Assert.ThrowsExactly<ArgumentException>(() => fixture.Telemetry.Start(sensitive));
        Assert.IsFalse(error.Message.Contains(sensitive, StringComparison.Ordinal));
        Assert.HasCount(0, fixture.Spans);
        Assert.HasCount(0, fixture.OperationLogs);
    }

    [TestMethod]
    public async Task Log_and_span_share_trace_and_resource_identity()
    {
        using TestHost fixture = new();
        await fixture.Host.StartAsync();
        using (ObservedOperation operation = fixture.Telemetry.Start("work.run"))
        {
            operation.Complete();
        }

        Assert.HasCount(1, fixture.Spans);
        Assert.HasCount(1, fixture.OperationLogs);
        SpanSnapshot span = fixture.Spans[0];
        LogSnapshot log = fixture.OperationLogs[0];
        Assert.AreEqual(span.TraceId, log.TraceId);
        Assert.AreEqual(span.SpanId, log.SpanId);
        Assert.AreEqual(ActivityStatusCode.Ok, span.Status);
        Assert.AreEqual("success", span.Outcome);
        Assert.AreEqual(LogLevel.Information, log.Level);
        Resource resource = fixture.Host.Services.GetRequiredService<TracerProvider>().GetResource();
        Assert.AreEqual("sample", resource.Attributes.Single(pair => pair.Key == "service.name").Value);
        Assert.AreEqual("0.1.0", resource.Attributes.Single(pair => pair.Key == "service.version").Value);
        Assert.AreEqual("Tests", resource.Attributes.Single(pair => pair.Key == "deployment.environment.name").Value);
    }

    [TestMethod]
    public async Task Failure_does_not_collect_exception_baggage_or_logging_scopes()
    {
        using TestHost fixture = new();
        await fixture.Host.StartAsync();
        const string sensitive = "sensitive-test-value";
        ILogger logger = fixture.Host.Services.GetRequiredService<ILogger<OperationTelemetryTests>>();
        using IDisposable? scope = logger.BeginScope(new Dictionary<string, object> { ["token"] = sensitive });
        using (ObservedOperation operation = fixture.Telemetry.Start("work.run"))
        {
            Activity.Current?.AddBaggage("email", sensitive);
            try
            {
                throw new InvalidOperationException(sensitive);
            }
            catch (InvalidOperationException)
            {
                operation.Fail();
            }
        }

        Assert.HasCount(1, fixture.Spans);
        Assert.HasCount(1, fixture.OperationLogs);
        Assert.AreEqual("failure", fixture.Spans[0].Outcome);
        Assert.AreEqual(ActivityStatusCode.Error, fixture.Spans[0].Status);
        LogSnapshot log = fixture.OperationLogs[0];
        Assert.IsFalse(log.HasException);
        Assert.AreEqual(0, log.ScopeCount);
        Assert.AreEqual(LogLevel.Warning, log.Level);
        Assert.IsFalse(string.Join(";", log.Attributes.Select(pair => pair.Value)).Contains(sensitive, StringComparison.Ordinal));
        Assert.IsFalse(string.Join(";", fixture.Spans[0].Tags.Select(pair => pair.Value)).Contains(sensitive, StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task Missing_completion_is_abandoned_and_disposal_is_idempotent()
    {
        using TestHost fixture = new();
        await fixture.Host.StartAsync();
        ObservedOperation operation = fixture.Telemetry.Start("work.run");
        operation.Dispose();
        operation.Dispose();
        Assert.HasCount(1, fixture.Spans);
        Assert.HasCount(1, fixture.OperationLogs);
        Assert.AreEqual("abandoned", fixture.Spans[0].Outcome);
    }

    [TestMethod]
    public async Task First_terminal_result_wins()
    {
        using TestHost fixture = new();
        await fixture.Host.StartAsync();
        using (ObservedOperation operation = fixture.Telemetry.Start("work.run"))
        {
            operation.Fail();
            operation.Complete();
        }
        Assert.AreEqual("failure", fixture.Spans.Single().Outcome);
    }

    [TestMethod]
    public async Task Nested_operations_preserve_parent_context_across_await()
    {
        using TestHost fixture = new();
        await fixture.Host.StartAsync();
        using Activity parent = new Activity("parent").Start();
        ActivitySpanId parentId = parent.SpanId;
        using (ObservedOperation outer = fixture.Telemetry.Start("work.run"))
        {
            ActivitySpanId outerId = Activity.Current!.SpanId;
            await Task.Yield();
            using (ObservedOperation inner = fixture.Telemetry.Start("work.run"))
            {
                Assert.AreEqual(parent.TraceId, Activity.Current!.TraceId);
                inner.Complete();
            }
            Assert.AreEqual(outerId, Activity.Current!.SpanId);
            outer.Complete();
        }
        Assert.AreSame(parent, Activity.Current);
        Assert.AreEqual(parentId, fixture.Spans.Last().ParentId);
        Assert.AreEqual(fixture.Spans.Last().SpanId, fixture.Spans.First().ParentId);
    }

    [TestMethod]
    public async Task Default_sampler_respects_unsampled_parent_without_losing_log_context()
    {
        using TestHost fixture = new(useDefaultSampler: true);
        await fixture.Host.StartAsync();
        using Activity parent = new Activity("parent").SetIdFormat(ActivityIdFormat.W3C).Start();
        parent.ActivityTraceFlags = ActivityTraceFlags.None;
        using (ObservedOperation operation = fixture.Telemetry.Start("work.run"))
        {
            operation.Complete();
        }
        Assert.HasCount(0, fixture.Spans);
        Assert.HasCount(1, fixture.OperationLogs);
        Assert.AreEqual(parent.TraceId, fixture.OperationLogs.Single().TraceId);
    }

    [TestMethod]
    public async Task Metrics_use_only_bounded_dimensions_and_seconds()
    {
        using TestHost fixture = new();
        List<(string Name, double Value, string Unit, KeyValuePair<string, object?>[] Tags)> measurements = [];
        using MeterListener listener = new();
        listener.InstrumentPublished = (instrument, meterListener) =>
        {
            if (instrument.Meter.Name == OperationTelemetry.InstrumentationName)
            {
                meterListener.EnableMeasurementEvents(instrument);
            }
        };
        listener.SetMeasurementEventCallback<long>((instrument, value, tags, _) =>
            measurements.Add((instrument.Name, value, instrument.Unit!, tags.ToArray())));
        listener.SetMeasurementEventCallback<double>((instrument, value, tags, _) =>
            measurements.Add((instrument.Name, value, instrument.Unit!, tags.ToArray())));
        listener.Start();
        await fixture.Host.StartAsync();
        using (ObservedOperation operation = fixture.Telemetry.Start("work.run"))
        {
            operation.Complete();
        }

        Assert.HasCount(2, measurements);
        Assert.AreEqual(1d, measurements.Single(item => item.Name == "huzstudio.operation.completed").Value);
        Assert.AreEqual("s", measurements.Single(item => item.Name == "huzstudio.operation.duration").Unit);
        foreach (var measurement in measurements)
        {
            Assert.IsTrue(measurement.Value >= 0);
            CollectionAssert.AreEquivalent(new[] { "operation.name", "operation.outcome" },
                measurement.Tags.Select(tag => tag.Key).ToArray());
        }
    }

    [TestMethod]
    public async Task Operation_registry_is_copied_at_registration()
    {
        HostApplicationBuilder builder = TestHost.CreateBuilder();
        string[] names = ["work.run"];
        builder.AddHuzstudioObservability("sample", "0.1.0", names);
        names[0] = "mutated";
        using IHost host = builder.Build();
        await host.StartAsync();
        OperationTelemetry telemetry = host.Services.GetRequiredService<OperationTelemetry>();
        using ObservedOperation operation = telemetry.Start("work.run");
        operation.Complete();
        Assert.ThrowsExactly<ArgumentException>(() => telemetry.Start("mutated"));
    }










}

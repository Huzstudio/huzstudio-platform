using System.Diagnostics.Metrics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.Platform.Api.Tests;

[TestClass]
public sealed class PlatformTests
{
    [TestMethod]
    public async Task Readiness_tracks_startup_and_stopping_without_external_dependencies()
    {
        await using var host = PlatformFixture.Create();
        var service = host.App.Services.GetRequiredService<HealthCheckService>();
        Assert.AreEqual(HealthStatus.Unhealthy, (await service.CheckHealthAsync()).Status);
        await host.StartAsync();
        using var ready = await host.Client.GetAsync("/health/ready");
        Assert.AreEqual(HttpStatusCode.OK, ready.StatusCode);
        Assert.AreEqual("healthy", (await ready.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());
        host.App.Services.GetRequiredService<IHostApplicationLifetime>().StopApplication();
        using var stopped = await host.Client.GetAsync("/health/ready");
        Assert.AreEqual(HttpStatusCode.ServiceUnavailable, stopped.StatusCode);
        Assert.AreEqual("unhealthy", (await stopped.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());
        using var live = await host.Client.GetAsync("/health/live");
        Assert.AreEqual(HttpStatusCode.OK, live.StatusCode);
    }

    [TestMethod]
    public async Task Health_does_not_consume_or_bypass_business_quota_on_other_paths()
    {
        await using var host = PlatformFixture.Create(new Dictionary<string, string?> { ["ApiProtection:RequestsPerMinute"] = "1" });
        await host.StartAsync();
        for (int index = 0; index < 5; index++)
        {
            using var probe = await host.Client.GetAsync("/health/ready");
            Assert.AreEqual(HttpStatusCode.OK, probe.StatusCode);
        }
        using var first = await host.Client.GetAsync("/health/ready/extra");
        Assert.AreEqual(HttpStatusCode.NotFound, first.StatusCode);
        using var rejected = await host.Client.GetAsync("/missing");
        Assert.AreEqual(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        using var stillReady = await host.Client.GetAsync("/health/ready");
        Assert.AreEqual(HttpStatusCode.OK, stillReady.StatusCode);
    }

    [TestMethod]
    public async Task Health_preserves_host_protection_head_and_method_contracts()
    {
        await using var host = PlatformFixture.Create();
        await host.StartAsync();
        using var spoof = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        spoof.Headers.Host = "untrusted.test";
        spoof.Headers.Add("X-Forwarded-Host", "localhost");
        using var rejected = await host.Client.SendAsync(spoof);
        Assert.AreEqual(HttpStatusCode.BadRequest, rejected.StatusCode);
        using var head = await host.Client.SendAsync(new HttpRequestMessage(HttpMethod.Head, "/health/ready"));
        Assert.AreEqual(HttpStatusCode.OK, head.StatusCode);
        Assert.AreEqual(0, (await head.Content.ReadAsByteArrayAsync()).Length);
        Assert.IsTrue(head.Headers.CacheControl!.NoStore);
        using var wrongMethod = await host.Client.PostAsync("/health/live", null);
        Assert.AreEqual(HttpStatusCode.MethodNotAllowed, wrongMethod.StatusCode);
        Assert.IsTrue(wrongMethod.Content.Headers.Allow.Contains("GET"));
    }

    [TestMethod]
    public void Invalid_identity_and_cleartext_production_fail_during_composition()
    {
        Assert.ThrowsExactly<ArgumentException>(() => PlatformFixture.Create(environment: "Production"));
        Assert.ThrowsExactly<ArgumentException>(() => PlatformFixture.Create(new Dictionary<string, string?> { ["Platform:ServiceName"] = "invalid identity" }));
        Assert.ThrowsExactly<ArgumentException>(() => PlatformFixture.Create(new Dictionary<string, string?> { ["ApiProtection:AllowedHosts:0"] = "*" }));
    }

    [TestMethod]
    public async Task Error_boundary_and_cancellation_are_kept_in_real_composition()
    {
        await using var host = PlatformFixture.Create();
        host.App.MapGet("/test/failure", (Func<IResult>)ThrowFailure);
        host.App.MapGet("/test/cancel", async (CancellationToken token) => await Task.Delay(Timeout.Infinite, token));
        await host.StartAsync();
        using var response = await host.Client.GetAsync("/test/failure");
        Assert.AreEqual(HttpStatusCode.InternalServerError, response.StatusCode);
        string body = await response.Content.ReadAsStringAsync();
        Assert.IsFalse(body.Contains("synthetic-sensitive-value", StringComparison.Ordinal));
        Assert.AreEqual(response.Headers.GetValues("X-Trace-Id").Single(), JsonDocument.Parse(body).RootElement.GetProperty("traceId").GetString());
        using CancellationTokenSource cancel = new(TimeSpan.FromMilliseconds(50));
        await Assert.ThrowsAsync<OperationCanceledException>(async () => await host.Client.GetAsync("/test/cancel", cancel.Token));
        using var live = await host.Client.GetAsync("/health/live");
        Assert.AreEqual(HttpStatusCode.OK, live.StatusCode);
    }

    [TestMethod]
    public async Task Probes_have_independent_concurrency_and_deadline_and_release_permits()
    {
        ControlledHealthCheck slow = new();
        await using var host = PlatformFixture.Create(configure: services =>
        {
            services.AddSingleton(slow);
            services.AddHealthChecks().AddCheck<ControlledHealthCheck>("controlled", tags: ["ready"]);
        });
        await host.StartAsync();
        Task<HttpResponseMessage> first = host.Client.GetAsync("/health/ready");
        Task<HttpResponseMessage> second = host.Client.GetAsync("/health/ready");
        await slow.Entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        using var rejected = await host.Client.GetAsync("/health/live");
        Assert.AreEqual(HttpStatusCode.ServiceUnavailable, rejected.StatusCode);
        using var timedFirst = await first.WaitAsync(TimeSpan.FromSeconds(5));
        using var timedSecond = await second.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.AreEqual(HttpStatusCode.ServiceUnavailable, timedFirst.StatusCode);
        Assert.AreEqual(HttpStatusCode.ServiceUnavailable, timedSecond.StatusCode);
        slow.Release.TrySetResult();
        using var recovered = await host.Client.GetAsync("/health/ready");
        Assert.AreEqual(HttpStatusCode.OK, recovered.StatusCode);
    }

    private static IResult ThrowFailure() => throw new InvalidOperationException("synthetic-sensitive-value");

    [TestMethod]
    public async Task Lifecycle_emits_bounded_operation_metrics_without_health_poll_metrics()
    {
        List<string> names = [];
        using MeterListener listener = new();
        listener.InstrumentPublished = (instrument, owner) =>
        {
            if (instrument.Meter.Name == "Huzstudio.Observability" && instrument.Name == "huzstudio.operation.completed")
            { owner.EnableMeasurementEvents(instrument); }
        };
        listener.SetMeasurementEventCallback<long>((_, _, tags, _) =>
        {
            foreach (var tag in tags)
            {
                if (tag.Key == "operation.name") { names.Add((string)tag.Value!); }
            }
        });
        listener.Start();
        await using var host = PlatformFixture.Create();
        await host.StartAsync();
        using var probe = await host.Client.GetAsync("/health/live");
        await host.App.StopAsync();
        CollectionAssert.AreEqual(new[] { "host.started", "host.stopping" }, names.ToArray());
    }
}

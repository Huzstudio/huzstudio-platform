using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Huzstudio.AspNetCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.AspNetCore.Tests;

[TestClass]
public sealed class ApiProtectionTests
{
    [TestMethod]
    public void Production_rejects_missing_hosts_wildcards_and_cleartext_configuration()
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
        Assert.ThrowsExactly<ArgumentException>(() => builder.AddHuzstudioApiProtection(new()));
        Assert.ThrowsExactly<ArgumentException>(() => builder.AddHuzstudioApiProtection(new() { AllowedHosts = ["*"] }));
        Assert.ThrowsExactly<ArgumentException>(() => builder.AddHuzstudioApiProtection(new() { AllowedHosts = ["api.test"], RequireHttps = false }));
        Assert.ThrowsExactly<ArgumentException>(() => builder.AddHuzstudioApiProtection(new() { AllowedHosts = ["api.test"], RequestsPerMinute = 0 }));
        Assert.ThrowsExactly<ArgumentException>(() => builder.AddHuzstudioApiProtection(new() { AllowedHosts = ["api.test"], CorsOrigins = ["https://*.test"] }));
    }

    [TestMethod]
    public async Task Unknown_host_and_untrusted_forwarded_host_are_rejected()
    {
        await using ProtectedApiHost fixture = await ProtectedApiHost.StartAsync();
        using HttpRequestMessage request = new(HttpMethod.Get, "/ping");
        request.Headers.Host = "attacker.test";
        request.Headers.Add("X-Forwarded-Host", "api.test");
        using HttpResponseMessage response = await fixture.Client.SendAsync(request);
        await AssertProblem(response, 400, "invalid_request");
    }

    [TestMethod]
    public async Task No_trusted_proxy_means_forwarded_proto_cannot_bypass_https()
    {
        await using ProtectedApiHost fixture = await ProtectedApiHost.StartAsync(https: false);
        using HttpRequestMessage request = new(HttpMethod.Get, "/ping");
        request.Headers.Add("X-Forwarded-Proto", "https");
        request.Headers.Add("X-Forwarded-For", "203.0.113.1");
        using HttpResponseMessage response = await fixture.Client.SendAsync(request);
        await AssertProblem(response, 400, "invalid_request");
        Assert.IsNull(response.Headers.Location);
    }

    [TestMethod]
    public async Task Only_explicit_proxy_socket_is_trusted()
    {
        ApiProtectionOptions policy = new() { AllowedHosts = ["api.test"], TrustedProxies = [IPAddress.Parse("192.0.2.1")] };
        await using ProtectedApiHost trusted = await ProtectedApiHost.StartAsync(policy, https: false, remote: IPAddress.Parse("192.0.2.1"));
        using HttpRequestMessage request = new(HttpMethod.Get, "/ping");
        request.Headers.Add("X-Forwarded-Proto", "https");
        request.Headers.Add("X-Forwarded-For", "203.0.113.1");
        using HttpResponseMessage accepted = await trusted.Client.SendAsync(request);
        Assert.AreEqual(HttpStatusCode.OK, accepted.StatusCode);
        await using ProtectedApiHost untrusted = await ProtectedApiHost.StartAsync(policy, https: false);
        using HttpRequestMessage spoof = new(HttpMethod.Get, "/ping");
        spoof.Headers.Add("X-Forwarded-Proto", "https");
        spoof.Headers.Add("X-Forwarded-For", "203.0.113.1");
        using HttpResponseMessage rejected = await untrusted.Client.SendAsync(spoof);
        await AssertProblem(rejected, 400, "invalid_request");
    }

    [TestMethod]
    public async Task Declared_oversized_body_is_rejected_before_reading()
    {
        await using ProtectedApiHost fixture = await ProtectedApiHost.StartAsync(new() { AllowedHosts = ["api.test"], MaxRequestBodyBytes = 16 });
        using HttpResponseMessage response = await fixture.Client.PostAsync("/body", new StringContent(new string('x', 17)));
        await AssertProblem(response, 413, "payload_too_large");
    }

    [TestMethod]
    public async Task Unknown_length_body_is_limited_during_streaming()
    {
        await using ProtectedApiHost fixture = await ProtectedApiHost.StartAsync(new() { AllowedHosts = ["api.test"], MaxRequestBodyBytes = 16 });
        using JsonContent body = JsonContent.Create(new { value = new string('x', 32) });
        Assert.IsNull(body.Headers.ContentLength);
        using HttpResponseMessage response = await fixture.Client.PostAsync("/body", body);
        await AssertProblem(response, 413, "payload_too_large");
    }

    [TestMethod]
    public async Task Encoded_bodies_require_a_separate_reviewed_decompression_policy()
    {
        await using ProtectedApiHost fixture = await ProtectedApiHost.StartAsync();
        using StringContent body = new("synthetic-body");
        body.Headers.ContentEncoding.Add("gzip");
        using HttpResponseMessage response = await fixture.Client.PostAsync("/body", body);
        await AssertProblem(response, 415, "unsupported_media_type");
    }

    [TestMethod]
    public async Task Failed_request_releases_concurrency_permit()
    {
        await using ProtectedApiHost fixture = await ProtectedApiHost.StartAsync(new() { AllowedHosts = ["api.test"], MaxConcurrentRequests = 1 });
        using HttpResponseMessage failed = await fixture.Client.GetAsync("/throw");
        await AssertProblem(failed, 500, "internal_error");
        using HttpResponseMessage next = await fixture.Client.GetAsync("/ping");
        Assert.AreEqual(HttpStatusCode.OK, next.StatusCode);
    }

    [TestMethod]
    public async Task Json_depth_is_bounded()
    {
        await using ProtectedApiHost fixture = await ProtectedApiHost.StartAsync();
        using StringContent body = new(new string('[', 40) + "0" + new string(']', 40), Encoding.UTF8, "application/json");
        using HttpResponseMessage response = await fixture.Client.PostAsync("/json", body);
        await AssertProblem(response, 400, "invalid_request");
    }

    [TestMethod]
    public async Task Quota_returns_429_and_retry_after_without_queueing()
    {
        await using ProtectedApiHost fixture = await ProtectedApiHost.StartAsync(new() { AllowedHosts = ["api.test"], RequestsPerMinute = 2 });
        using HttpResponseMessage first = await fixture.Client.GetAsync("/ping");
        using HttpResponseMessage second = await fixture.Client.GetAsync("/ping");
        Assert.AreEqual(HttpStatusCode.OK, first.StatusCode);
        Assert.AreEqual(HttpStatusCode.OK, second.StatusCode);
        using HttpResponseMessage rejected = await fixture.Client.GetAsync("/ping");
        await AssertProblem(rejected, 429, "rate_limit_exceeded");
        Assert.IsTrue(rejected.Headers.RetryAfter!.Delta > TimeSpan.Zero);
    }

    [TestMethod]
    public async Task Concurrency_cap_rejects_and_releases_permits()
    {
        await using ProtectedApiHost fixture = await ProtectedApiHost.StartAsync(new() { AllowedHosts = ["api.test"], MaxConcurrentRequests = 1 });
        Task<HttpResponseMessage> running = fixture.Client.GetAsync("/hold");
        await fixture.Entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        using HttpResponseMessage rejected = await fixture.Client.GetAsync("/ping");
        await AssertProblem(rejected, 429, "rate_limit_exceeded");
        fixture.Release.TrySetResult();
        using HttpResponseMessage completed = await running;
        Assert.AreEqual(HttpStatusCode.NoContent, completed.StatusCode);
        using HttpResponseMessage next = await fixture.Client.GetAsync("/ping");
        Assert.AreEqual(HttpStatusCode.OK, next.StatusCode);
    }

    [TestMethod]
    public async Task Cooperative_deadline_returns_safe_503()
    {
        await using ProtectedApiHost fixture = await ProtectedApiHost.StartAsync(new()
        {
            AllowedHosts = ["api.test"],
            RequestTimeout = TimeSpan.FromMilliseconds(100)
        });
        using HttpResponseMessage response = await fixture.Client.GetAsync("/wait").WaitAsync(TimeSpan.FromSeconds(5));
        await AssertProblem(response, 503, "service_unavailable");
    }

    [TestMethod]
    [DataRow("https://admin.test", true)]
    [DataRow("https://attacker.test", false)]
    public async Task Cors_allows_only_explicit_origins_without_credentials(string origin, bool allowed)
    {
        await using ProtectedApiHost fixture = await ProtectedApiHost.StartAsync(new()
        {
            AllowedHosts = ["api.test"],
            CorsOrigins = ["https://admin.test"]
        });
        using HttpRequestMessage request = new(HttpMethod.Options, "/ping");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "GET");
        using HttpResponseMessage response = await fixture.Client.SendAsync(request);
        Assert.AreEqual(allowed, response.Headers.Contains("Access-Control-Allow-Origin"));
        Assert.IsFalse(response.Headers.Contains("Access-Control-Allow-Credentials"));
        if (allowed)
        {
            Assert.AreEqual(origin, response.Headers.GetValues("Access-Control-Allow-Origin").Single());
        }
    }

    [TestMethod]
    public async Task Server_client_and_log_defaults_are_bounded()
    {
        await using ProtectedApiHost fixture = await ProtectedApiHost.StartAsync();
        KestrelServerOptions server = fixture.App.Services.GetRequiredService<IOptions<KestrelServerOptions>>().Value;
        Assert.AreEqual(1024L * 1024, server.Limits.MaxRequestBodySize);
        Assert.AreEqual(128L, server.Limits.MaxConcurrentConnections);
        Assert.AreEqual(16 * 1024, server.Limits.MaxRequestHeadersTotalSize);
        Assert.IsFalse(server.AddServerHeader);
        HttpClient client = fixture.App.Services.GetRequiredService<IHttpClientFactory>().CreateClient(ApiProtectionExtensions.OutboundClientName);
        Assert.AreEqual(TimeSpan.FromSeconds(3), client.Timeout);
        HttpMessageHandler handler = fixture.App.Services.GetRequiredService<IHttpMessageHandlerFactory>().CreateHandler(ApiProtectionExtensions.OutboundClientName);
        while (handler is DelegatingHandler outer)
        {
            handler = outer.InnerHandler!;
        }
        SocketsHttpHandler sockets = (SocketsHttpHandler)handler;
        Assert.IsFalse(sockets.AllowAutoRedirect);
        Assert.IsFalse(sockets.UseCookies);
        Assert.AreEqual(16, sockets.MaxConnectionsPerServer);
        ILogger logger = fixture.App.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Huzstudio.Observability.OperationTelemetry");
        Assert.IsFalse(logger.IsEnabled(LogLevel.Information));
        using HttpResponseMessage response = await fixture.Client.GetAsync("/ping");
        Assert.AreEqual("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.IsTrue(response.Headers.CacheControl!.NoStore);
        Assert.AreEqual("max-age=15552000", response.Headers.GetValues("Strict-Transport-Security").Single());
    }

    private static async Task AssertProblem(HttpResponseMessage response, int status, string code)
    {
        Assert.AreEqual(status, (int)response.StatusCode);
        JsonElement problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(code, problem.GetProperty("code").GetString());
        Assert.AreEqual(response.Headers.GetValues("X-Trace-Id").Single(), problem.GetProperty("traceId").GetString());
    }
}

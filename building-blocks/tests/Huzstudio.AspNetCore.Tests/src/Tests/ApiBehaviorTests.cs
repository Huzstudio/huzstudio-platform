using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Huzstudio.AspNetCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.AspNetCore.Tests;

[TestClass]
public sealed class ApiBehaviorTests
{
    private const string Secret = ApiHost.Secret;

    [TestMethod]
    public void Registration_fails_fast_for_missing_or_duplicate_setup()
    {
        ServiceCollection services = new();
        services.AddLogging();
        using ServiceProvider missing = services.BuildServiceProvider();
        Assert.ThrowsExactly<InvalidOperationException>(() => new ApplicationBuilder(missing).UseHuzstudioApi());
        services.AddHuzstudioApi();
        Assert.ThrowsExactly<InvalidOperationException>(() => services.AddHuzstudioApi());
        using ServiceProvider configured = services.BuildServiceProvider();
        ApplicationBuilder app = new(configured);
        app.UseHuzstudioApi();
        Assert.ThrowsExactly<InvalidOperationException>(() => app.UseHuzstudioApi());
    }

    [TestMethod]
    public void Validation_factory_rejects_untrusted_field_paths_without_echoing_them()
    {
        ArgumentException exception = Assert.ThrowsExactly<ArgumentException>(() =>
            HuzstudioApiResults.Validation(new ApiValidationFailure("private@example.invalid", ApiValidationRule.Required)));
        Assert.IsFalse(exception.Message.Contains("private@example.invalid", StringComparison.Ordinal));
        Assert.ThrowsExactly<ArgumentException>(() => HuzstudioApiResults.Validation());
    }

    [TestMethod]
    [DataRow(400, "invalid_request")]
    [DataRow(404, "resource_not_found")]
    [DataRow(409, "conflict")]
    [DataRow(412, "precondition_failed")]
    [DataRow(413, "payload_too_large")]
    [DataRow(429, "rate_limit_exceeded")]
    [DataRow(502, "bad_gateway")]
    [DataRow(503, "service_unavailable")]
    [DataRow(504, "gateway_timeout")]
    public async Task Bare_statuses_use_safe_problem_details(int status, string code)
    {
        await using ApiHost fixture = await ApiHost.StartAsync();
        using HttpResponseMessage response = await fixture.Client.GetAsync($"/status/{status}");
        JsonElement problem = await ReadProblem(response, status, code);
        Assert.AreEqual("urn:huzstudio:problem:" + code.Replace('_', '-'), problem.GetProperty("type").GetString());
    }

    [TestMethod]
    public async Task Unknown_route_and_method_preserve_http_semantics()
    {
        await using ApiHost fixture = await ApiHost.StartAsync();
        using HttpResponseMessage missing = await fixture.Client.GetAsync("/not-found?secret=" + Secret);
        await ReadProblem(missing, 404, "resource_not_found");
        using HttpResponseMessage method = await fixture.Client.PostAsync("/ok", null);
        await ReadProblem(method, 405, "method_not_allowed");
        Assert.IsTrue(method.Content.Headers.Allow.Contains("GET"));
    }

    [TestMethod]
    public async Task Exceptions_are_safe_in_development_and_package_logs()
    {
        await using ApiHost fixture = await ApiHost.StartAsync();
        using HttpResponseMessage response = await fixture.Client.GetAsync("/throw?secret=" + Secret);
        JsonElement problem = await ReadProblem(response, 500, "internal_error");
        Assert.IsFalse(problem.TryGetProperty("detail", out _));
        Assert.IsFalse(problem.TryGetProperty("instance", out _));
        Assert.IsTrue(fixture.Logs.Any(entry => entry.Contains("API request failed", StringComparison.Ordinal)));
        Assert.IsFalse(fixture.Logs.Any(entry => entry.Contains(Secret, StringComparison.Ordinal)));
    }

    [TestMethod]
    [DataRow("{", "application/json", 400, "invalid_request")]
    [DataRow("{\"quantity\":\"private-input-sentinel\"}", "application/json", 400, "invalid_request")]
    [DataRow("private-input-sentinel", "text/plain", 415, "unsupported_media_type")]
    public async Task Binding_errors_do_not_expose_attempted_values(string body, string contentType, int status, string code)
    {
        await using ApiHost fixture = await ApiHost.StartAsync();
        using HttpResponseMessage response = await fixture.Client.PostAsync("/json", new StringContent(body, Encoding.UTF8, contentType));
        await ReadProblem(response, status, code);
    }

    [TestMethod]
    public async Task Explicit_validation_preserves_only_static_fields_and_catalogued_rules()
    {
        await using ApiHost fixture = await ApiHost.StartAsync();
        using HttpResponseMessage response = await fixture.Client.GetAsync("/validation");
        JsonElement problem = await ReadProblem(response, 400, "validation_failed");
        JsonElement error = problem.GetProperty("errors")[0];
        Assert.AreEqual("name", error.GetProperty("field").GetString());
        Assert.AreEqual("required", error.GetProperty("code").GetString());
        Assert.AreEqual("This field is required.", error.GetProperty("message").GetString());
    }

    [TestMethod]
    public async Task Native_validation_does_not_echo_dictionary_keys_or_messages()
    {
        await using ApiHost fixture = await ApiHost.StartAsync();
        using HttpResponseMessage response = await fixture.Client.GetAsync("/native-validation");
        JsonElement problem = await ReadProblem(response, 400, "validation_failed");
        Assert.AreEqual("$", problem.GetProperty("errors")[0].GetProperty("field").GetString());
    }

    [TestMethod]
    public async Task Automatic_net10_validation_uses_safe_problem_writer()
    {
        await using ApiHost fixture = await ApiHost.StartAsync();
        using HttpResponseMessage response = await fixture.Client.PostAsJsonAsync("/auto-validation", new { name = "" });
        await ReadProblem(response, 400, "validation_failed");
    }

    [TestMethod]
    public async Task Native_problem_does_not_echo_detail_instance_or_custom_extensions()
    {
        await using ApiHost fixture = await ApiHost.StartAsync();
        using HttpResponseMessage response = await fixture.Client.GetAsync("/native-problem");
        JsonElement problem = await ReadProblem(response, 409, "conflict");
        Assert.IsFalse(problem.TryGetProperty("detail", out _));
        Assert.IsFalse(problem.TryGetProperty("instance", out _));
        Assert.IsFalse(problem.TryGetProperty("token", out _));
    }

    [TestMethod]
    public async Task Authorization_challenge_and_forbid_are_json_without_redirects()
    {
        await using ApiHost fixture = await ApiHost.StartAsync();
        using HttpResponseMessage challenge = await fixture.Client.GetAsync("/admin-only");
        await ReadProblem(challenge, 401, "authentication_required");
        Assert.AreEqual("Test", challenge.Headers.WwwAuthenticate.Single().Scheme);
        Assert.IsNull(challenge.Headers.Location);
        using HttpRequestMessage request = new(HttpMethod.Get, "/admin-only");
        request.Headers.Add("Test-User", "authenticated");
        using HttpResponseMessage forbid = await fixture.Client.SendAsync(request);
        await ReadProblem(forbid, 403, "access_denied");
        Assert.IsNull(forbid.Headers.Location);
    }

    [TestMethod]
    public async Task Retry_after_is_preserved()
    {
        await using ApiHost fixture = await ApiHost.StartAsync();
        using HttpResponseMessage response = await fixture.Client.GetAsync("/rate-limit");
        await ReadProblem(response, 429, "rate_limit_exceeded");
        Assert.AreEqual(TimeSpan.FromSeconds(30), response.Headers.RetryAfter!.Delta);
    }

    [TestMethod]
    [DataRow("application/json")]
    [DataRow("application/problem+json")]
    [DataRow("*/*")]
    [DataRow("application/*")]
    public async Task Accepted_problem_formats_produce_problem_json(string accept)
    {
        await using ApiHost fixture = await ApiHost.StartAsync();
        using HttpRequestMessage request = new(HttpMethod.Get, "/throw");
        request.Headers.Accept.ParseAdd(accept);
        using HttpResponseMessage response = await fixture.Client.SendAsync(request);
        await ReadProblem(response, 500, "internal_error");
    }

    [TestMethod]
    [DataRow("text/html")]
    [DataRow("application/json;q=0,application/problem+json;q=0,*/*;q=1")]
    [DataRow("application/json;q=1,application/problem+json;q=0")]
    public async Task Unacceptable_error_format_keeps_status_and_trace_without_a_body(string accept)
    {
        await using ApiHost fixture = await ApiHost.StartAsync();
        using HttpRequestMessage request = new(HttpMethod.Get, "/throw");
        request.Headers.Accept.ParseAdd(accept);
        using HttpResponseMessage response = await fixture.Client.SendAsync(request);
        Assert.AreEqual(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.AreEqual("", await response.Content.ReadAsStringAsync());
        Assert.IsTrue(response.Headers.Contains("X-Trace-Id"));
    }

    [TestMethod]
    [DataRow("text/html")]
    [DataRow("application/json;q=0,*/*;q=1")]
    public async Task Negotiated_json_rejects_unacceptable_success_format(string accept)
    {
        await using ApiHost fixture = await ApiHost.StartAsync();
        using HttpRequestMessage request = new(HttpMethod.Get, "/ok");
        request.Headers.Accept.ParseAdd(accept);
        using HttpResponseMessage response = await fixture.Client.SendAsync(request);
        Assert.AreEqual(HttpStatusCode.NotAcceptable, response.StatusCode);
    }

    [TestMethod]
    public async Task Success_json_has_no_envelope()
    {
        await using ApiHost fixture = await ApiHost.StartAsync();
        using HttpResponseMessage response = await fixture.Client.GetAsync("/ok");
        JsonElement value = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("ready", value.GetProperty("state").GetString());
        Assert.IsFalse(value.TryGetProperty("success", out _));
        Assert.IsTrue(response.Headers.Contains("X-Trace-Id"));
    }

    [TestMethod]
    public async Task Incoming_trace_header_is_not_reflected_and_traceparent_is_correlated()
    {
        using ActivityListener listener = new()
        {
            ShouldListenTo = _ => true,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            SampleUsingParentId = (ref ActivityCreationOptions<string> _) => ActivitySamplingResult.AllData
        };
        ActivitySource.AddActivityListener(listener);
        await using ApiHost fixture = await ApiHost.StartAsync();
        using HttpRequestMessage request = new(HttpMethod.Get, "/throw");
        request.Headers.Add("X-Trace-Id", Secret);
        const string parentTrace = "4bf92f3577b34da6a3ce929d0e0e4736";
        request.Headers.Add("traceparent", $"00-{parentTrace}-00f067aa0ba902b7-00");
        using HttpResponseMessage response = await fixture.Client.SendAsync(request);
        JsonElement problem = await ReadProblem(response, 500, "internal_error");
        Assert.AreEqual(parentTrace, problem.GetProperty("traceId").GetString());
    }

    [TestMethod]
    [DataRow("/throw", 500)]
    [DataRow("/ok", 200)]
    public async Task Head_responses_are_bodyless(string path, int status)
    {
        await using ApiHost fixture = await ApiHost.StartAsync();
        using HttpResponseMessage response = await fixture.Client.SendAsync(new HttpRequestMessage(HttpMethod.Head, path));
        Assert.AreEqual(status, (int)response.StatusCode);
        Assert.AreEqual("", await response.Content.ReadAsStringAsync());
        Assert.IsTrue(response.Headers.Contains("X-Trace-Id"));
    }

    [TestMethod]
    public async Task No_content_remains_bodyless()
    {
        await using ApiHost fixture = await ApiHost.StartAsync();
        using HttpResponseMessage response = await fixture.Client.GetAsync("/no-content");
        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);
        Assert.AreEqual("", await response.Content.ReadAsStringAsync());
        Assert.IsTrue(response.Headers.Contains("X-Trace-Id"));
    }

    [TestMethod]
    public async Task Started_response_is_not_rewritten_as_problem_details()
    {
        await using ApiHost fixture = await ApiHost.StartAsync();
        await Assert.ThrowsAsync<HttpRequestException>(async () =>
        {
            using HttpResponseMessage response = await fixture.Client.GetAsync("/started");
            await response.Content.ReadAsStringAsync();
        });
        Assert.AreEqual(200, fixture.StartedFailureStatus);
    }

    [TestMethod]
    public async Task Client_cancellation_is_not_converted_to_500()
    {
        ServiceCollection services = new();
        services.AddLogging();
        services.AddHuzstudioApi();
        using ServiceProvider provider = services.BuildServiceProvider();
        ApplicationBuilder app = new(provider);
        app.UseHuzstudioApi();
        app.Run(_ => throw new OperationCanceledException());
        DefaultHttpContext context = new() { RequestServices = provider };
        context.RequestAborted = new CancellationToken(canceled: true);
        await Assert.ThrowsAsync<OperationCanceledException>(() => app.Build()(context));
        Assert.AreEqual(200, context.Response.StatusCode);
    }

    private static async Task<JsonElement> ReadProblem(HttpResponseMessage response, int status, string code)
    {
        Assert.AreEqual(status, (int)response.StatusCode);
        Assert.AreEqual("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        string body = await response.Content.ReadAsStringAsync();
        Assert.IsFalse(body.Contains(Secret, StringComparison.Ordinal));
        using JsonDocument document = JsonDocument.Parse(body);
        JsonElement problem = document.RootElement.Clone();
        Assert.AreEqual(status, problem.GetProperty("status").GetInt32());
        Assert.AreEqual(code, problem.GetProperty("code").GetString());
        string trace = problem.GetProperty("traceId").GetString()!;
        Assert.AreEqual(32, trace.Length);
        Assert.IsTrue(trace.All(character => char.IsAsciiHexDigitLower(character)));
        Assert.AreEqual(trace, response.Headers.GetValues("X-Trace-Id").Single());
        return problem;
    }








}

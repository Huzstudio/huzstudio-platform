using System.Diagnostics;
using Huzstudio.AspNetCore;

namespace Huzstudio.Platform.Identity.PublicApi;

internal sealed class PublicProtocolMiddleware(RequestDelegate next, IConfiguration configuration, ILogger<PublicProtocolMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        string? trackedEndpoint = HttpMethods.IsPost(context.Request.Method) && context.Request.Path == "/connect/introspect"
            ? "dine-introspection"
            : HttpMethods.IsGet(context.Request.Method) && context.Request.Path == "/.well-known/openid-configuration"
                ? "discovery"
                : null;
        long started = Stopwatch.GetTimestamp();
        var policy = configuration.GetRequiredSection("ApiProtection").Get<ApiProtectionOptions>()!;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers.CacheControl = "no-store";
            context.Response.Headers.XContentTypeOptions = "nosniff";
            context.Response.Headers["Referrer-Policy"] = "no-referrer";
            context.Response.Headers["X-Trace-Id"] = Activity.Current?.TraceId.ToString() ?? ActivityTraceId.CreateRandom().ToString();
            if (policy.RequireHttps && context.Request.IsHttps) { context.Response.Headers.StrictTransportSecurity = "max-age=15552000"; }
            return Task.CompletedTask;
        });
        try
        {
            if (!policy.AllowedHosts.Contains(context.Request.Host.Host, StringComparer.OrdinalIgnoreCase) || policy.RequireHttps && !context.Request.IsHttps
                || context.Request.ContentLength > 16384 || context.Request.Headers.ContentEncoding.Count > 0)
            { context.Response.StatusCode = 400; await context.Response.WriteAsJsonAsync(new { error = "invalid_request" }); return; }
            var size = context.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>();
            if (size is { IsReadOnly: false }) { size.MaxRequestBodySize = 16384; }
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested) { throw; }
        catch (Exception error) when (!context.Response.HasStarted)
        {
            bool invalid = error is BadHttpRequestException;
            if (!invalid) { logger.LogError(new EventId(3003, "PublicProtocolFailed"), "Public protocol request failed."); }
            context.Response.Clear(); context.Response.StatusCode = invalid ? 400 : 500;
            await context.Response.WriteAsJsonAsync(new { error = invalid ? "invalid_request" : "server_error" }, context.RequestAborted);
        }
        finally
        {
            var elapsed = Stopwatch.GetElapsedTime(started);
            if (trackedEndpoint is not null && elapsed >= TimeSpan.FromMilliseconds(500))
            {
                logger.LogWarning("Slow public protocol endpoint {Endpoint} completed with {StatusCode} after {ElapsedMilliseconds}ms; trace {TraceId}",
                    trackedEndpoint, context.Response.StatusCode, elapsed.TotalMilliseconds, Activity.Current?.TraceId.ToString());
            }
        }
    }
}

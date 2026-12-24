using System.Diagnostics;
using System.Diagnostics.Metrics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;

namespace Huzstudio.Platform.Hosting;

internal sealed class OperationalRequestTelemetry(RequestDelegate next, ILogger<OperationalRequestTelemetry> logger)
{
    internal const string MeterName = "Huzstudio.Platform.Http";
    private static readonly Meter Meter = new(MeterName);
    private static readonly Counter<long> Requests = Meter.CreateCounter<long>("huzstudio.http.requests", description: "HTTP request count with fixed route templates only.");
    private static readonly Histogram<double> Duration = Meter.CreateHistogram<double>("huzstudio.http.duration", "s");
    public async Task InvokeAsync(HttpContext context)
    {
        long start = Stopwatch.GetTimestamp();
        bool failed = false;
        try { await next(context); }
        catch { failed = true; throw; }
        finally
        {
            string route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? "unmatched";
            string method = context.Request.Method is "GET" or "POST" or "PUT" or "DELETE" or "PATCH" or "HEAD" or "OPTIONS" ? context.Request.Method : "other";
            int status = failed ? 500 : context.Response.StatusCode;
            double seconds = Stopwatch.GetElapsedTime(start).TotalSeconds;
            var tags = new TagList { { "route", route }, { "method", method }, { "status", status } };
            Requests.Add(1, tags); Duration.Record(seconds, tags);
            // No actual URL/query/body, headers, user identifiers, IP, exceptions or credential values.
            logger.Log(status >= 500 ? LogLevel.Error : status >= 400 ? LogLevel.Warning : LogLevel.Information, new EventId(1200, "HttpCompleted"), "HTTP {Method} {Route} completed with {Status}", method, route, status);
        }
    }
}

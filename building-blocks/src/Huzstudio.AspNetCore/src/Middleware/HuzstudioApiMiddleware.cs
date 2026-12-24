using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Huzstudio.AspNetCore;

internal sealed class HuzstudioApiMiddleware(RequestDelegate next, ILogger<HuzstudioApiMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context, IProblemDetailsService problems)
    {
        using Activity? fallback = Activity.Current?.IdFormat == ActivityIdFormat.W3C
            ? null : new Activity("Huzstudio.HttpRequest").SetIdFormat(ActivityIdFormat.W3C).Start();
        string traceId = ApiTrace.GetId(context);
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[ApiTrace.HeaderName] = traceId;
            return Task.CompletedTask;
        });

        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // No synthetic 500 for a disconnected caller.
            throw;
        }
        catch (Exception exception) when (!context.Response.HasStarted)
        {
            int status = exception is BadHttpRequestException badRequest
                ? badRequest.StatusCode : StatusCodes.Status500InternalServerError;
            context.Response.Clear();
            context.Response.StatusCode = status;
            if (status >= 500)
            {
                // Intentionally omit exception, path, query, and caller-controlled values.
                logger.LogError(new EventId(2001, "ApiRequestFailed"),
                    "API request failed with status {StatusCode}; trace {TraceId}", status, traceId);
            }
            await problems.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = { Status = status }
            });
            return;
        }

        if (!context.Response.HasStarted && context.Response.StatusCode >= 400 &&
            string.IsNullOrEmpty(context.Response.ContentType) &&
            context.Response.ContentLength is null or 0)
        {
            await problems.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = { Status = context.Response.StatusCode }
            });
        }
    }
}

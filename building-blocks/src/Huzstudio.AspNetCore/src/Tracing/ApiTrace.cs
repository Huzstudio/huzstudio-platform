using System.Diagnostics;
using Microsoft.AspNetCore.Http;

namespace Huzstudio.AspNetCore;

internal static class ApiTrace
{
    private static readonly object ItemKey = new();
    internal const string HeaderName = "X-Trace-Id";

    internal static string GetId(HttpContext context)
    {
        if (context.Items[ItemKey] is string existing)
        {
            return existing;
        }

        ActivityTraceId traceId = Activity.Current?.TraceId ?? default;
        string id = (traceId != default ? traceId : ActivityTraceId.CreateRandom()).ToHexString();
        context.Items[ItemKey] = id;
        return id;
    }
}

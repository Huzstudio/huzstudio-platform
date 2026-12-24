using System.Diagnostics;

namespace Huzstudio.Observability.Tests;

internal sealed record SpanSnapshot(ActivityTraceId TraceId, ActivitySpanId SpanId,
    ActivitySpanId ParentId, ActivityStatusCode Status, string? Outcome,
    KeyValuePair<string, object?>[] Tags);

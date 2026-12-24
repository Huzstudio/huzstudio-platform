using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace Huzstudio.Observability.Tests;

internal sealed record LogSnapshot(ActivityTraceId TraceId, ActivitySpanId SpanId,
    LogLevel Level, bool HasException, KeyValuePair<string, object?>[] Attributes, int ScopeCount);

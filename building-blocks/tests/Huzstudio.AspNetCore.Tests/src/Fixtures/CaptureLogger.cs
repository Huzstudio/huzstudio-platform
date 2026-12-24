using Microsoft.Extensions.Logging;

namespace Huzstudio.AspNetCore.Tests;

internal sealed class CaptureLogger(string category, List<string> entries) : ILogger
{
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public bool IsEnabled(LogLevel logLevel) => category.StartsWith("Huzstudio.", StringComparison.Ordinal);
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        if (IsEnabled(logLevel))
        {
            entries.Add(formatter(state, exception) + exception?.Message);
        }
    }
}

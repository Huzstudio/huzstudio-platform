using Microsoft.Extensions.Logging;

namespace Huzstudio.AspNetCore.Tests;

internal sealed class CaptureLoggerProvider(List<string> entries) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => new CaptureLogger(categoryName, entries);
    public void Dispose() { }
}

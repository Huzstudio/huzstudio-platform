namespace Huzstudio.Platform.Hosting;

/// <summary>Static host identity; no request data belongs here.</summary>
public sealed record PlatformOptions
{
    public string ServiceName { get; init; } = "";
    public string ServiceVersion { get; init; } = "";
}

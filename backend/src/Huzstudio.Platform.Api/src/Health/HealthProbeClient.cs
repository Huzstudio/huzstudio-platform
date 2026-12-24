namespace Huzstudio.Platform.Api;

internal static class HealthProbeClient
{
    // Image probe has a fixed loopback target: it cannot become a configurable HTTP proxy.
    internal static async Task<int> RunAsync()
    {
        using HttpClient client = new(new SocketsHttpHandler { AllowAutoRedirect = false, UseProxy = false })
        {
            Timeout = TimeSpan.FromSeconds(2)
        };
        try
        {
            using HttpResponseMessage response = await client.GetAsync("http://127.0.0.1:8080/health/ready");
            return response.IsSuccessStatusCode ? 0 : 1;
        }
        catch (HttpRequestException) { return 1; }
        catch (OperationCanceledException) { return 1; }
    }
}

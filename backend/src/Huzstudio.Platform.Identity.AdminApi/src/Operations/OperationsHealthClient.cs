namespace Huzstudio.Platform.Identity.AdminApi;

internal sealed class OperationsHealthClient(IHttpClientFactory clients, IConfiguration configuration)
{
    internal async Task<OperationsHealth[]> ReadAsync(CancellationToken token)
    {
        var results = new List<OperationsHealth>();
        foreach (string service in new[] { "huzstudio-platform-api", "huzstudio-identity-public", "huzstudio-identity-admin" })
        {
            string? origin = configuration["Operations:Services:" + service];
            if (string.IsNullOrWhiteSpace(origin)) { results.Add(new(service, "unconfigured", "unconfigured", DateTimeOffset.UtcNow)); continue; }
            using var client = clients.CreateClient("Huzstudio.Operations.Health");
            string live = await Probe(client, origin.TrimEnd('/') + "/health/live", token), ready = await Probe(client, origin.TrimEnd('/') + "/health/ready", token);
            results.Add(new(service, live, ready, DateTimeOffset.UtcNow));
        }
        return results.ToArray();
    }
    private static async Task<string> Probe(HttpClient client, string path, CancellationToken token)
    {
        try { using var request = new HttpRequestMessage(HttpMethod.Get, path); using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token); return response.IsSuccessStatusCode ? "healthy" : "unhealthy"; }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException or IOException) { return "unreachable"; }
    }
}

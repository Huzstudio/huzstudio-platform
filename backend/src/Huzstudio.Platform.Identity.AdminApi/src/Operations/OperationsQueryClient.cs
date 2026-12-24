using System.Net.Http.Headers;
using System.Text.Json;

namespace Huzstudio.Platform.Identity.AdminApi;

internal sealed class OperationsQueryClient(IHttpClientFactory clients, IConfiguration configuration)
{
    /// <summary>Alert rule states for one service, or null when telemetry is unavailable (never treated as resolved).</summary>
    internal async Task<OperationsAlert[]?> AlertsAsync(string service, CancellationToken token)
    {
        string? origin = configuration["Operations:GrafanaOrigin"];
        if (string.IsNullOrWhiteSpace(origin) || !OperationsSelection.KnownService(service)) { return null; }
        using var request = new HttpRequestMessage(HttpMethod.Get, origin.TrimEnd('/') + OperationsQueries.Path("alerts", new(service, 15, "traffic", "", ""), DateTimeOffset.UtcNow.ToUnixTimeSeconds()));
        string? credential = configuration["Operations:GrafanaReadToken"]; if (!string.IsNullOrWhiteSpace(credential)) { request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", credential); }
        try
        {
            using var client = clients.CreateClient("Huzstudio.Operations"); using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
            if (!response.IsSuccessStatusCode) { return null; }
            await response.Content.LoadIntoBufferAsync(262144, token);
            using var json = JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(token));
            return OperationsAlertReader.Read(json.RootElement, service);
        }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException or IOException or JsonException or InvalidOperationException or KeyNotFoundException or FormatException) { return null; }
    }
    internal async Task<IResult> ReadAsync(string kind, OperationsSelection selection, CancellationToken token)
    {
        string? origin = configuration["Operations:GrafanaOrigin"];
        if (string.IsNullOrWhiteSpace(origin)) { return Results.StatusCode(503); }
        string service = selection.Service;
        string path = OperationsQueries.Path(kind, selection, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        using var request = new HttpRequestMessage(HttpMethod.Get, origin.TrimEnd('/') + path);
        string? credential = configuration["Operations:GrafanaReadToken"]; if (!string.IsNullOrWhiteSpace(credential)) { request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", credential); }
        try
        {
            using var client = clients.CreateClient("Huzstudio.Operations"); using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
            if (!response.IsSuccessStatusCode) { return Results.StatusCode(503); }
            await using var stream = await response.Content.ReadAsStreamAsync(token); using var body = new MemoryStream(); byte[] buffer = new byte[8192]; int count;
            while ((count = await stream.ReadAsync(buffer, token)) > 0) { if (body.Length + count > 262144) { return Results.StatusCode(503); } await body.WriteAsync(buffer.AsMemory(0, count), token); }
            if (kind == "alerts")
            {
                try { using var json = JsonDocument.Parse(body.ToArray()); return Results.Ok(new { items = OperationsAlertReader.Read(json.RootElement, service) }); }
                catch (Exception error) when (error is JsonException or InvalidOperationException or KeyNotFoundException or FormatException) { return Results.StatusCode(503); }
            }
            return Results.Content(System.Text.Encoding.UTF8.GetString(body.ToArray()), "application/json");
        }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException or IOException) { return Results.StatusCode(503); }
    }
}

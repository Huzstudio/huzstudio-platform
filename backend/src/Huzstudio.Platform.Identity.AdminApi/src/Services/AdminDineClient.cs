using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace Huzstudio.Platform.Identity.AdminApi;

/// <summary>Signed server-to-server calls to Dine's internal management surface (never exposed through a gateway).</summary>
internal sealed class AdminDineClient(IHttpClientFactory clients, IConfiguration config)
{
    internal Task<AdminServiceReply> GetAsync(string actor, string pathAndQuery, CancellationToken token) => SendAsync(actor, HttpMethod.Get, pathAndQuery, null, token);
    internal Task<AdminServiceReply> PostAsync(string actor, string pathAndQuery, JsonNode body, CancellationToken token) => SendAsync(actor, HttpMethod.Post, pathAndQuery, Encoding.UTF8.GetBytes(body.ToJsonString()), token);
    private async Task<AdminServiceReply> SendAsync(string actor, HttpMethod method, string pathAndQuery, byte[]? body, CancellationToken token)
    {
        string? origin = config["Management:DineBaseUrl"], key = config["Management:DineSigningKey"];
        if (string.IsNullOrEmpty(origin) || string.IsNullOrEmpty(key) || !pathAndQuery.StartsWith("/internal/admin/v1/dine/", StringComparison.Ordinal)) { return AdminServiceReply.Unavailable; }
        using var request = new HttpRequestMessage(method, new Uri(new Uri(origin), pathAndQuery));
        string time = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        string message = body is null ? $"dine-management.read\n{actor}\n{time}\nGET\n{request.RequestUri!.PathAndQuery}"
            : $"dine-billing.write\n{actor}\n{time}\nPOST\n{request.RequestUri!.PathAndQuery}\n{Convert.ToHexString(SHA256.HashData(body))}";
        if (body is not null) { request.Content = new ByteArrayContent(body); request.Content.Headers.ContentType = new("application/json"); }
        request.Headers.Add("X-Dine-Actor", actor); request.Headers.Add("X-Dine-Time", time);
        request.Headers.Add("X-Dine-Signature", Convert.ToHexString(HMACSHA256.HashData(Convert.FromBase64String(key), Encoding.UTF8.GetBytes(message))));
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token); deadline.CancelAfter(TimeSpan.FromSeconds(8));
        try
        {
            using var client = clients.CreateClient("Huzstudio.DineBilling");
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token);
            int status = (int)response.StatusCode;
            if (status is 400 or 404 or 409 or 412 or 429) { return new(status, null); }
            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentType?.MediaType != "application/json") { return AdminServiceReply.Unavailable; }
            return new(status, await AdminServiceReply.ReadAsync(response, deadline.Token));
        }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException or IOException or System.Text.Json.JsonException) { return AdminServiceReply.Unavailable; }
    }
}

using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace Huzstudio.AspNetCore;

internal sealed class TurnstileVerifier(IHttpClientFactory clients, TurnstileSettings settings)
{
    internal async Task<int> VerifyAsync(HttpContext context, string action)
    {
        if (!settings.Enabled) { return 0; }
        var values = context.Request.Headers["X-Turnstile-Token"];
        string? token = values.Count == 1 ? values[0] : null;
        if (string.IsNullOrWhiteSpace(token) || token.Length > 2048 || token.Any(value => char.IsWhiteSpace(value) || char.IsControl(value) || value == ',')) { return 400; }
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
        deadline.CancelAfter(TimeSpan.FromSeconds(3));
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://challenges.cloudflare.com/turnstile/v0/siteverify")
        { Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["secret"] = settings.Secret, ["response"] = token }) };
        using var client = clients.CreateClient("Huzstudio.Turnstile");
        try
        {
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token);
            if (!response.IsSuccessStatusCode) { return 503; }
            await using var stream = await response.Content.ReadAsStreamAsync(deadline.Token);
            using var buffer = new MemoryStream(); byte[] chunk = new byte[4096]; int count;
            while ((count = await stream.ReadAsync(chunk, deadline.Token)) > 0)
            {
                if (buffer.Length + count > 16384) { return 503; }
                await buffer.WriteAsync(chunk.AsMemory(0, count), deadline.Token);
            }
            var reply = JsonSerializer.Deserialize<TurnstileReply>(buffer.ToArray(), new JsonSerializerOptions(JsonSerializerDefaults.Web));
            var now = DateTimeOffset.UtcNow;
            return reply is { Success: true, Timestamp: not null } && reply.Action == action && settings.Hostnames.Contains(reply.Hostname, StringComparer.OrdinalIgnoreCase)
                && reply.Timestamp >= now.AddMinutes(-5) && reply.Timestamp <= now.AddSeconds(30) ? 0 : 400;
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested) { throw; }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException or IOException or JsonException) { return 503; }
    }
}

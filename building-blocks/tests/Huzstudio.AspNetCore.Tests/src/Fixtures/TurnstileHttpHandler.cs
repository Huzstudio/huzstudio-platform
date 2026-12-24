using System.Net;
using System.Text;
using System.Text.Json;

namespace Huzstudio.AspNetCore.Tests;

internal sealed class TurnstileHttpHandler(string scenario) : HttpMessageHandler
{
    internal int Calls { get; private set; }
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Calls++;
        if (request.RequestUri?.AbsoluteUri != "https://challenges.cloudflare.com/turnstile/v0/siteverify") { throw new InvalidOperationException(); }
        string body = await request.Content!.ReadAsStringAsync(cancellationToken);
        if (body.Contains("remoteip", StringComparison.Ordinal) || !body.Contains("secret=synthetic-secret", StringComparison.Ordinal)) { throw new InvalidOperationException(); }
        if (scenario == "outage") { return new(HttpStatusCode.ServiceUnavailable); }
        if (scenario == "timeout") { await Task.Delay(10000, cancellationToken); }
        string reply = scenario == "oversized" ? new string('x', 16385) : scenario == "malformed" ? "{}bad" : JsonSerializer.Serialize(new
        {
            success = scenario != "invalid" && (scenario != "replay" || Calls == 1),
            hostname = scenario == "hostname" ? "attacker.invalid" : "admin.example.invalid",
            action = scenario == "action" ? "other_form" : "test_form",
            challenge_ts = DateTimeOffset.UtcNow.AddMinutes(scenario == "expired" ? -6 : scenario == "future" ? 2 : 0)
        });
        return new(HttpStatusCode.OK) { Content = new StringContent(reply, Encoding.UTF8, "application/json") };
    }
}

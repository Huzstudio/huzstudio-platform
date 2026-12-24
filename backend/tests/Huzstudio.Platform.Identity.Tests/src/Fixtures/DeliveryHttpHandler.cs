using System.Net;

namespace Huzstudio.Platform.Identity.Tests;

internal sealed class DeliveryHttpHandler : HttpMessageHandler
{
    internal string? Target { get; private set; }
    internal string? IdempotencyKey { get; private set; }
    internal string? Authorization { get; private set; }
    internal string? Body { get; private set; }
    internal HttpStatusCode Status { get; set; } = HttpStatusCode.OK;
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Target = request.RequestUri?.ToString(); IdempotencyKey = request.Headers.GetValues("Idempotency-Key").Single();
        Authorization = request.Headers.Authorization?.ToString(); Body = await request.Content!.ReadAsStringAsync(cancellationToken);
        return new(Status) { Content = new StringContent("synthetic-provider-response-not-to-be-logged") };
    }
}

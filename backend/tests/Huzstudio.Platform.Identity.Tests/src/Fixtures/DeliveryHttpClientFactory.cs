namespace Huzstudio.Platform.Identity.Tests;

internal sealed class DeliveryHttpClientFactory(DeliveryHttpHandler handler) : IHttpClientFactory
{
    public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
}

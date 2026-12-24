using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Huzstudio.Platform.Identity.Hosting;

public sealed class ResendEmailSender(IHttpClientFactory clients, ResendEmailOptions options)
{
    public async Task SendAsync(string scope, Guid deliveryId, IdentityEmail email, CancellationToken cancellationToken)
    {
        if (scope is not ("huzstudio-identity" or "huzstudio-admin")) { throw new ArgumentException("An owned delivery scope is required.", nameof(scope)); }
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.resend.com/emails");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);
        request.Headers.Add("Idempotency-Key", scope + "/" + deliveryId.ToString("N"));
        var payload = new Dictionary<string, object>
        {
            ["from"] = options.FromName + " <" + options.FromEmail + ">",
            ["to"] = new[] { email.Recipient },
            ["subject"] = email.Subject,
            ["text"] = email.Text
        };
        if (email.Html is not null) { payload["html"] = email.Html; }
        request.Content = JsonContent.Create(payload);
        using var client = clients.CreateClient("Huzstudio.Resend");
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (!response.IsSuccessStatusCode) { throw new InvalidOperationException("Identity message delivery was not accepted."); }
    }
}

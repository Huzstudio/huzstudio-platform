using Huzstudio.Platform.Hosting;
using System.Net.Http.Headers;
using System.Text;
using Huzstudio.Platform.Identity.Hosting;

namespace Huzstudio.Platform.Identity.AdminApi;

internal sealed class PublicDirectoryClient(IHttpClientFactory clients, IConfiguration configuration)
{
    internal async Task<IResult> ReadAsync(string actor, int? pageSize, string? search, string? cursor, CancellationToken token, string? state = null, int? countryId = null)
    {
        var parameters = new Dictionary<string, string?>
        { ["pageSize"] = (pageSize ?? 25).ToString(System.Globalization.CultureInfo.InvariantCulture), ["search"] = search, ["cursor"] = cursor };
        if (!string.IsNullOrEmpty(state)) { parameters["state"] = state; }
        if (countryId is not null) { parameters["countryId"] = countryId.Value.ToString(System.Globalization.CultureInfo.InvariantCulture); }
        var query = Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString("/internal/admin/v1/users", parameters);
        return await SendAsync(actor, "public-users.read", HttpMethod.Get, query, null, null, null, token);
    }
    internal async Task<IResult> SendAsync(string actor, string scope, HttpMethod method, string path, byte[]? payload, string? etag, HttpContext? context, CancellationToken token)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(3));
        token = deadline.Token;
        bool platform = scope.StartsWith("platform-", StringComparison.Ordinal);
        string? address = configuration[platform ? "Management:PlatformBaseUrl" : "Management:PublicBaseUrl"], secret = configuration[platform ? "Management:PlatformSigningKey" : "Management:SigningKey"];
        if (string.IsNullOrWhiteSpace(address) || string.IsNullOrWhiteSpace(secret)) { return Results.StatusCode(503); }
        using var request = new HttpRequestMessage(method, new Uri(new Uri(address), path));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", new ManagementAssertion(secret, platform ? "huzstudio-platform-management" : "huzstudio-public-management").Issue(actor, scope, method.Method, request.RequestUri!.PathAndQuery, payload is { Length: > 0 } ? Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(payload)) : ""));
        if (payload is { Length: > 0 }) { request.Content = new ByteArrayContent(payload); request.Content.Headers.ContentType = new("application/json"); }
        if (!string.IsNullOrWhiteSpace(etag)) { request.Headers.TryAddWithoutValidation("If-Match", etag); }
        using var client = clients.CreateClient("Huzstudio.Management");
        try
        {
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
            if (response.StatusCode == System.Net.HttpStatusCode.BadRequest) { return AdminResults.Invalid("query"); }
            if (response.StatusCode is System.Net.HttpStatusCode.NotFound or System.Net.HttpStatusCode.Conflict or System.Net.HttpStatusCode.PreconditionFailed || (int)response.StatusCode == 428) { return Results.StatusCode((int)response.StatusCode); }
            if (response.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
            {
                if (context is not null && response.Headers.RetryAfter?.Delta is { } delay)
                { context.Response.Headers.RetryAfter = Math.Clamp((int)delay.TotalSeconds, 1, 3600).ToString(System.Globalization.CultureInfo.InvariantCulture); }
                return Results.StatusCode(429);
            }
            if (!response.IsSuccessStatusCode) { return Results.StatusCode(503); }
            if (context is not null && response.Headers.ETag is not null) { context.Response.Headers.ETag = response.Headers.ETag.ToString(); }
            if (response.StatusCode == System.Net.HttpStatusCode.NoContent) { return Results.NoContent(); }
            await using var body = await response.Content.ReadAsStreamAsync(token);
            using var buffer = new MemoryStream(); byte[] chunk = new byte[8192]; int count;
            while ((count = await body.ReadAsync(chunk, token)) > 0)
            { if (buffer.Length + count > 524288) { return Results.StatusCode(503); } await buffer.WriteAsync(chunk.AsMemory(0, count), token); }
            if (scope == "public-users.media.read" && path.EndsWith("/photo", StringComparison.Ordinal))
            {
                if (response.Content.Headers.ContentType?.MediaType != "image/webp" || buffer.Length > 262144) { return Results.StatusCode(503); }
                return Results.File(buffer.ToArray(), "image/webp");
            }
            return Results.Content(Encoding.UTF8.GetString(buffer.ToArray()), "application/json", Encoding.UTF8, (int)response.StatusCode);
        }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException or IOException) { return Results.StatusCode(503); }
    }
}

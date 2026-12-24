using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Huzstudio.Platform.Identity.AdminApi;

/// <summary>Bounded JSON reply from an owning service; Json is null when the call failed or returned no body.</summary>
internal sealed record AdminServiceReply(int Status, JsonNode? Json)
{
    internal static readonly AdminServiceReply Unavailable = new(503, null);
    internal bool Ok => Status is >= 200 and < 300 && Json is not null;
    internal IResult ToResult() => Ok ? Results.Content(Json!.ToJsonString(), "application/json", System.Text.Encoding.UTF8, Status) : Results.StatusCode(Status is >= 200 and < 300 ? 503 : Status);
    internal static async Task<JsonNode?> ReadAsync(HttpResponseMessage response, CancellationToken token)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(token); using var body = new MemoryStream(); byte[] chunk = new byte[8192]; int count;
        while ((count = await stream.ReadAsync(chunk, token)) > 0) { if (body.Length + count > 1048576) { return null; } await body.WriteAsync(chunk.AsMemory(0, count), token); }
        return body.Length == 0 ? null : JsonNode.Parse(body.ToArray(), documentOptions: new() { MaxDepth = 32 });
    }
    /// <summary>Converts a forwarded PublicApi/PlatformApi result into a parsed reply without re-requesting.</summary>
    internal static AdminServiceReply From(IResult result) => result switch
    {
        ContentHttpResult { StatusCode: >= 200 and < 300, ResponseContent: { } text } content => new(content.StatusCode ?? 200, JsonNode.Parse(text, documentOptions: new() { MaxDepth = 32 })),
        IStatusCodeHttpResult { StatusCode: { } code } => new(code, null),
        _ => Unavailable
    };
}

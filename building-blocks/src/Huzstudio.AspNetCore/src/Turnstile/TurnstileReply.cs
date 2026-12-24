using System.Text.Json.Serialization;

namespace Huzstudio.AspNetCore;

internal sealed record TurnstileReply(bool Success, string? Hostname, string? Action, [property: JsonPropertyName("challenge_ts")] DateTimeOffset? Timestamp);

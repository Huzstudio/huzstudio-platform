using System.Text.Json.Serialization;

namespace Huzstudio.Platform.Api;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record DineOrganizationRequest(string Subject, string Name, Guid RequestId);

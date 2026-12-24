using System.Text.Json.Serialization;

namespace Huzstudio.Platform.Api;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record DinePublicAccessRequest(Guid OrganizationId);

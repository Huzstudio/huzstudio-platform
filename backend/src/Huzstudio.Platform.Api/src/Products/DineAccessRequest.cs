using System.Text.Json.Serialization;

namespace Huzstudio.Platform.Api;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record DineAccessRequest(string Subject, Guid OrganizationId, bool Write);

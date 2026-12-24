using System.Text.Json.Nodes;

namespace Huzstudio.Platform.Identity.AdminApi;

/// <summary>Resolves a Dine audience to owner user ids through the owning services; recipients stay bounded to 1000.</summary>
internal sealed class AdminSegmentResolver(AdminDineClient dine, PublicDirectoryClient directory)
{
    internal static readonly string[] Segments = ["dine_pro_owners", "dine_free_owners", "dine_onboarding_incomplete", "dine_payment_attention", "dine_no_published_menu", "organizations"];
    internal async Task<(int Status, string[] UserIds, int Organizations, bool Truncated)> ResolveAsync(string actor, string segment, string[]? organizationIds, CancellationToken token)
    {
        string[] organizations;
        bool truncated = false;
        if (segment == "organizations")
        {
            if (organizationIds is not { Length: >= 1 and <= 50 } || organizationIds.Any(id => !Guid.TryParseExact(id, "D", out _))) { return (400, Array.Empty<string>(), 0, false); }
            organizations = organizationIds.Distinct().ToArray();
        }
        else
        {
            if (!Segments.Contains(segment)) { return (400, Array.Empty<string>(), 0, false); }
            var reply = await dine.GetAsync(actor, "/internal/admin/v1/dine/segments/" + segment, token);
            if (!reply.Ok || reply.Json!["organizationIds"] is not JsonArray ids) { return (reply.Status is 400 or 404 ? reply.Status : 503, Array.Empty<string>(), 0, false); }
            organizations = ids.Select(node => node!.GetValue<string>()).ToArray();
            truncated = reply.Json!["truncated"]?.GetValue<bool>() == true;
        }
        var users = new HashSet<string>(StringComparer.Ordinal);
        foreach (var chunk in organizations.Chunk(25))
        {
            var result = AdminServiceReply.From(await directory.SendAsync(actor, "platform-billing-owners.read", HttpMethod.Get, "/internal/admin/v1/platform/billing-owners?ids=" + string.Join(',', chunk), null, null, null, token));
            if (!result.Ok || result.Json!["items"] is not JsonArray items) { return (503, Array.Empty<string>(), 0, false); }
            foreach (var item in items) { foreach (var id in item!["userIds"]!.AsArray()) { users.Add(id!.GetValue<string>()); } truncated |= item!["truncated"]?.GetValue<bool>() == true; }
            if (users.Count > 1000) { return (409, Array.Empty<string>(), organizations.Length, true); }
        }
        return (200, users.Order(StringComparer.Ordinal).ToArray(), organizations.Length, truncated);
    }
}

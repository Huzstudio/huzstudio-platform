using System.Text.Json;
namespace Huzstudio.Platform.Identity.AdminApi;

internal static class OperationsAlertReader
{
    internal static OperationsAlert[] Read(JsonElement root, string service)
    {
        var rows = new List<OperationsAlert>();
        foreach (var group in root.GetProperty("data").GetProperty("groups").EnumerateArray())
        {
            if (group.GetProperty("name").GetString() != "huzstudio-platform") { continue; }
            foreach (var rule in group.GetProperty("rules").EnumerateArray())
            {
                if (rule.GetProperty("type").GetString() != "alerting" || rule.GetProperty("labels").GetProperty("service_name").GetString() != service) { continue; }
                string name = rule.GetProperty("name").GetString() ?? "";
                if (!name.StartsWith("Huzstudio", StringComparison.Ordinal) || rows.Count >= 32) { continue; }
                DateTimeOffset? activeAt = null;
                foreach (var alert in rule.GetProperty("alerts").EnumerateArray()) { if (alert.TryGetProperty("activeAt", out var at) && at.TryGetDateTimeOffset(out var parsed)) { activeAt = parsed; break; } }
                rows.Add(new(name, service, rule.GetProperty("state").GetString() ?? "unknown", rule.GetProperty("labels").GetProperty("severity").GetString() ?? "warning", rule.GetProperty("annotations").GetProperty("summary").GetString() ?? "", rule.GetProperty("duration").GetDouble(), rule.GetProperty("lastEvaluation").GetDateTimeOffset(), rule.GetProperty("health").GetString() ?? "unknown", activeAt));
            }
        }
        return rows.ToArray();
    }
}

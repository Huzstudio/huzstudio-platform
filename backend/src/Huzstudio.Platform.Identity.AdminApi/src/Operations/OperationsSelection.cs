namespace Huzstudio.Platform.Identity.AdminApi;

internal sealed record OperationsSelection(string Service, int Minutes, string View, string Level, string Search)
{
    internal static bool KnownService(string? service) => service is "huzstudio-platform-api" or "huzstudio-identity-public" or "huzstudio-identity-admin";
    internal static OperationsSelection? Parse(IQueryCollection query)
    {
        if (query.Keys.Any(key => key is not ("service" or "window" or "view" or "level" or "search")) || query.Any(pair => pair.Value.Count != 1)) { return null; }
        string service = query["service"].ToString(), window = query["window"].ToString(), view = query["view"].ToString(), level = query["level"].ToString(), search = query["search"].ToString();
        int minutes = window switch { "" or "15m" => 15, "1h" => 60, "6h" => 360, "24h" => 1440, _ => 0 };
        if (!KnownService(service) || minutes == 0 || view is not ("" or "traffic" or "resources" or "database") || level is not ("" or "all" or "info" or "warning" or "error") || search.Length > 100 || search.Any(char.IsControl)) { return null; }
        return new(service, minutes, view == "" ? "traffic" : view, level, search);
    }
}

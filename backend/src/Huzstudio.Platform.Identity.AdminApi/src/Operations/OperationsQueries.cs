using System.Text.Json;
namespace Huzstudio.Platform.Identity.AdminApi;

internal static class OperationsQueries
{
    internal static string Path(string kind, OperationsSelection selection, long end)
    {
        if (kind == "alerts") { return "/api/datasources/proxy/uid/prometheus/api/v1/rules?type=alert"; }
        string service = selection.Service;
        string expression = kind switch
        {
            "metrics" => Metrics(selection),
            "endpoints" => Endpoints(service),
            "alert-history" => "ALERTS{alertname=~\"Huzstudio.*\",service_name=\"" + service + "\",alertstate=\"firing\"}",
            "logs" => Logs(selection),
            "duration" => "histogram_quantile(0.95, sum by (le) (rate(huzstudio_http_duration_seconds_bucket{service_name=\"" + service + "\"}[5m])))",
            "requests" => "sum(rate(huzstudio_http_requests_total{service_name=\"" + service + "\"}[5m]))",
            _ => throw new ArgumentException("Unknown operation kind.", nameof(kind))
        };
        string query = Uri.EscapeDataString(expression);
        if (kind == "logs")
        {
            return "/api/datasources/proxy/uid/loki/loki/api/v1/query_range?limit=100&direction=backward&since=" + selection.Minutes + "m&query=" + query;
        }
        if (kind is "metrics" or "alert-history")
        {
            long start = end - selection.Minutes * 60;
            int step = Math.Max(30, selection.Minutes * 60 / 120);
            return "/api/datasources/proxy/uid/prometheus/api/v1/query_range?start=" + start + "&end=" + end + "&step=" + step + "&query=" + query;
        }
        return "/api/datasources/proxy/uid/prometheus/api/v1/query?query=" + query;
    }
    internal static string Metrics(OperationsSelection selection)
    {
        string labels = "{service_name=\"" + selection.Service + "\"}";
        string requests = "huzstudio_http_requests_total" + labels;
        string histogram = "huzstudio_http_duration_seconds_bucket" + labels;
        var expressions = new Dictionary<string, string>();
        if (selection.View == "traffic")
        {
            expressions["requests"] = "sum(rate(" + requests + "[5m]))";
            expressions["errors"] = "100 * sum(rate(huzstudio_http_requests_total{service_name=\"" + selection.Service + "\",status=~\"5..\"}[5m])) / sum(rate(" + requests + "[5m]))";
            foreach (string percentile in new[] { "50", "95", "99" }) { expressions["p" + percentile] = "histogram_quantile(0." + percentile + ", sum by(le)(rate(" + histogram + "[5m])))"; }
            for (int code = 2; code <= 5; code++) { expressions[code + "xx"] = "sum(rate(huzstudio_http_requests_total{service_name=\"" + selection.Service + "\",status=~\"" + code + "..\"}[5m]))"; }
        }
        else if (selection.View == "resources")
        {
            expressions["cpu"] = "100 * max(huzstudio_process_cpu_ratio" + labels + ")";
            expressions["memory"] = "max(huzstudio_process_memory_bytes" + labels + ")";
            expressions["ready"] = "min(huzstudio_service_ready" + labels + ")";
            expressions["sampleAge"] = "time() - max(huzstudio_process_sample_timestamp_seconds" + labels + ")";
        }
        else
        {
            foreach (string metric in new[] { "bytes", "connections", "available" }) { expressions[metric] = "max(huzstudio_database_" + metric + labels + ")"; }
            foreach (string metric in new[] { "commits", "rollbacks", "deadlocks" }) { expressions[metric] = "sum(clamp_min(deriv(huzstudio_database_" + metric + labels + "[5m]),0))"; }
            expressions["cacheRatio"] = "100 * sum(clamp_min(deriv(huzstudio_database_cache_hits" + labels + "[5m]),0)) / (sum(clamp_min(deriv(huzstudio_database_cache_hits" + labels + "[5m]),0)) + sum(clamp_min(deriv(huzstudio_database_disk_reads" + labels + "[5m]),0)))";
            expressions["sampleAge"] = "time() - max(huzstudio_database_sample_timestamp" + labels + ")";
        }
        // Ignore dead instances once their own sampled timestamp is older than45 seconds.
        string freshness = " and on(service_instance_id) (huzstudio_process_sample_timestamp_seconds" + labels + ">time()-45)";
        if (selection.View == "resources")
        {
            expressions["cpu"] = "100 * max(huzstudio_process_cpu_ratio" + labels + freshness + ")";
            expressions["memory"] = "max(huzstudio_process_memory_bytes" + labels + freshness + ")";
            expressions["ready"] = "min(huzstudio_service_ready" + labels + freshness + ")";
        }
        return string.Join(" or ", expressions.Select(pair => "label_replace((" + pair.Value + "),\"panel_metric\",\"" + pair.Key + "\",\"\",\"\")"));
    }
    internal static string Endpoints(string service) => "topk(10,histogram_quantile(0.95,sum by(le,route,method)(rate(huzstudio_http_duration_seconds_bucket{service_name=\"" + service + "\"}[5m]))))";
    internal static string Logs(OperationsSelection selection)
    {
        string expression = "{service_name=\"" + selection.Service + "\"}";
        if (selection.Level is "info" or "warning" or "error") { expression += " | severity_text=" + JsonSerializer.Serialize(selection.Level switch { "info" => "Information", "warning" => "Warning", _ => "Error" }); }
        if (selection.Search.Length > 0) { expression += " | line_format \"{{.Method}} {{.Route}} {{.Status}} {{.OperationName}} {{__line__}}\" |= " + JsonSerializer.Serialize(selection.Search); }
        return expression;
    }
}

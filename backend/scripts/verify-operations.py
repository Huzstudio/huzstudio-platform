"""Verify owned loopback API exports sanitized logs and metrics to an explicit local collector."""
import json
import os
from pathlib import Path
import signal
import socket
import subprocess
import tempfile
import time
import urllib.error
import urllib.parse
import urllib.request

ROOT = Path(__file__).resolve().parents[1]
HTTP = urllib.request.build_opener(urllib.request.ProxyHandler({}))


def get(url):
    with HTTP.open(url, timeout=5) as response:
        return json.load(response)


def main():
    origin = os.environ.get("OPERATIONS_GRAFANA_ORIGIN", "http://127.0.0.1:3030")
    otlp = os.environ.get("OPERATIONS_OTLP_ORIGIN", "http://127.0.0.1:4318")
    for value in (origin, otlp):
        parsed = urllib.parse.urlparse(value)
        if parsed.scheme != "http" or parsed.hostname not in ("localhost", "127.0.0.1") or parsed.username or parsed.password:
            raise RuntimeError("This verifier only accepts explicit loopback telemetry origins")
    for _ in range(180):
        try:
            if get(origin + "/api/health")["database"] == "ok": break
        except (OSError, urllib.error.URLError): time.sleep(0.5)
    else: raise RuntimeError("Grafana startup exceeded budget")
    with socket.socket() as reserved:
        reserved.bind(("127.0.0.1", 0))
        port = reserved.getsockname()[1]
    with tempfile.TemporaryFile() as log:
        environment = {key: value for key, value in os.environ.items() if not key.startswith(("Identity__", "Organizations__", "Media__", "Resend__"))}
        environment.update({"DOTNET_ENVIRONMENT": "Development", "Urls": f"http://127.0.0.1:{port}", "Operations__TelemetryEnabled": "true", "Operations__OtlpEndpoint": otlp, "ASPNETCORE_CONTENTROOT": str(ROOT / "src/Huzstudio.Platform.Api")})
        process = subprocess.Popen(["dotnet", str(ROOT / "src/Huzstudio.Platform.Api/bin/Release/net10.0/Huzstudio.Platform.Api.dll")], cwd=ROOT, env=environment, stdout=log, stderr=subprocess.STDOUT, start_new_session=True)
        try:
            for _ in range(100):
                try:
                    if get(f"http://127.0.0.1:{port}/health/ready")["status"] == "healthy": break
                except (OSError, urllib.error.URLError): time.sleep(0.1)
            else: raise RuntimeError("Operational smoke API startup failed")
            sentinel = "synthetic-private-query-not-for-telemetry"
            for _ in range(8):
                try: HTTP.open(f"http://127.0.0.1:{port}/missing?password=" + sentinel, timeout=3)
                except urllib.error.HTTPError as error:
                    if error.code != 404: raise
            query = 'sum(huzstudio_http_requests_total{service_name="huzstudio-platform-api"})'
            for _ in range(60):
                try:
                    metrics = get(origin + "/api/datasources/proxy/uid/prometheus/api/v1/query?query=" + urllib.parse.quote(query))
                    if metrics.get("data", {}).get("result"): break
                except (OSError, urllib.error.URLError, json.JSONDecodeError): pass
                time.sleep(1)
            else: raise RuntimeError("HTTP metrics did not reach the collector")
            query = '{service_name="huzstudio-platform-api"}'
            for _ in range(60):
                try:
                    logs = get(origin + "/api/datasources/proxy/uid/loki/loki/api/v1/query_range?limit=100&since=5m&query=" + urllib.parse.quote(query))
                    if logs.get("data", {}).get("result"): break
                except (OSError, urllib.error.URLError, json.JSONDecodeError): pass
                time.sleep(1)
            else: raise RuntimeError("Operational logs did not reach the collector")
            serialized = json.dumps(logs)
            if sentinel in serialized or "password=" in serialized: raise RuntimeError("Private request query leaked into telemetry")
            # The runtime worker emits real process resource and readiness samples.
            for metric in ("huzstudio_process_memory_bytes", "huzstudio_process_sample_timestamp_seconds", "huzstudio_service_ready"):
                for _ in range(30):
                    metric_result = get(origin + "/api/datasources/proxy/uid/prometheus/api/v1/query?query=" + urllib.parse.quote(metric + '{service_name="huzstudio-platform-api"}'))
                    if metric_result.get("data", {}).get("result"): break
                    time.sleep(1)
                else: raise RuntimeError("Runtime telemetry sample missing")
            for _ in range(60):
                try:
                    rules = get(origin + "/api/datasources/proxy/uid/prometheus/api/v1/rules?type=alert")
                except urllib.error.HTTPError as error:
                    if error.code not in (404, 502, 503): raise
                    time.sleep(1)
                    continue
                owned = [rule for group in rules["data"]["groups"] if group["name"] == "huzstudio-platform" for rule in group["rules"]]
                if len(owned) == 21 and all(rule.get("health") == "ok" for rule in owned): break
                time.sleep(1)
            else: raise RuntimeError("Alert rules missing or not evaluated successfully")
            dashboard = get(origin + "/api/dashboards/uid/huzstudio-overview")
            assert dashboard["dashboard"]["uid"] == "huzstudio-overview"
            print("Local dashboard, real process metrics, 21 alert rules and sanitized logs verified; private query absent.")
        finally:
            if process.poll() is None: os.killpg(process.pid, signal.SIGTERM)
            if process.wait(timeout=15) != 0: raise RuntimeError("Operational smoke API did not stop cleanly")


if __name__ == "__main__":
    main()

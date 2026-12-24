"""Build and test an isolated Compose project; never stop unrelated containers."""
import json
import os
import socket
from pathlib import Path
import subprocess
import time
import urllib.request
import uuid

ROOT = Path(__file__).resolve().parents[1]
project = "platform-smoke-" + uuid.uuid4().hex[:10]
with socket.socket() as reservation:
    reservation.bind(("127.0.0.1", 0))
    port = reservation.getsockname()[1]
environment = {**os.environ, "API_LOCAL_PORT": str(port)}


def run(*args, capture=False):
    return subprocess.run(args, cwd=ROOT, check=True, text=True, capture_output=capture, timeout=600, env=environment)


try:
    run("docker", "compose", "-p", project, "build")
    run("docker", "compose", "-p", project, "up", "-d", "--wait", "--wait-timeout", "60")
    container = run("docker", "compose", "-p", project, "ps", "-q", "api", capture=True).stdout.strip()
    data = json.loads(run("docker", "inspect", container, capture=True).stdout)[0]
    assert data["State"]["Health"]["Status"] == "healthy"
    assert data["Config"]["User"] not in ("", "0", "root")
    assert data["HostConfig"]["ReadonlyRootfs"]
    assert data["HostConfig"]["PortBindings"]["8080/tcp"][0]["HostIp"] == "127.0.0.1"
    for route in ("live", "ready"):
        with urllib.request.urlopen(f"http://127.0.0.1:{port}/health/{route}", timeout=3) as response:
            assert response.status == 200
            assert json.load(response) == {"status": "healthy"}
    started = time.monotonic()
    run("docker", "compose", "-p", project, "stop", "-t", "15")
    stopped = json.loads(run("docker", "inspect", container, capture=True).stdout)[0]
    assert stopped["State"]["ExitCode"] == 0
    assert time.monotonic() - started < 15
    print("Container health, non-root/read-only/loopback and graceful stop passed.")
finally:
    run("docker", "compose", "-p", project, "down", "--remove-orphans")

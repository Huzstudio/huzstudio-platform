"""Exercise only an owned disposable admin frontend container."""
import json
import subprocess
import time
import urllib.request
import uuid

name = "admin-smoke-" + uuid.uuid4().hex[:10]
try:
    subprocess.run(["docker", "run", "--detach", "--rm", "--name", name, "--publish", "127.0.0.1::3000", "--read-only", "--tmpfs", "/tmp:rw,noexec,nosuid,size=32m", "--cap-drop", "ALL", "--security-opt", "no-new-privileges", "--memory", "512m", "--cpus", "1", "huzstudio-admin:local"], check=True, capture_output=True)
    info = json.loads(subprocess.check_output(["docker", "inspect", name]))[0]
    assert info["Config"]["User"] == "node"
    port = info["NetworkSettings"]["Ports"]["3000/tcp"][0]["HostPort"]
    for _ in range(60):
        try:
            with urllib.request.urlopen("http://127.0.0.1:" + port + "/login", timeout=3) as response:
                assert response.status == 200 and "nonce-" in response.headers["Content-Security-Policy"]
                assert "Yönetim paneline giriş" in response.read().decode()
                break
        except (OSError, AssertionError):
            time.sleep(0.25)
    else:
        raise RuntimeError("Admin container did not become ready")
    print("Admin non-root/read-only container serves login with nonce CSP.")
finally:
    subprocess.run(["docker", "stop", "--time", "10", name], capture_output=True)

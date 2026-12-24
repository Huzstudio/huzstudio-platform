"""Exercise only an owned loopback process and verify graceful shutdown."""
import asyncio
import json
import os
import signal
import socket
import urllib.error
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def get(url, expected=200):
    try:
        with urllib.request.urlopen(url, timeout=3) as response:
            status, headers, body = response.status, response.headers, response.read()
    except urllib.error.HTTPError as error:
        status, headers, body = error.code, error.headers, error.read()
    if status != expected or "X-Trace-Id" not in headers:
        raise AssertionError("Unexpected local HTTP status or missing trace header")
    return json.loads(body)


async def main():
    # Select an unused loopback port. A bind race fails the smoke, never kills another process.
    with socket.socket() as reservation:
        reservation.bind(("127.0.0.1", 0))
        port = reservation.getsockname()[1]
    address = f"http://127.0.0.1:{port}"
    env = {**os.environ, "DOTNET_ENVIRONMENT": "Development", "Urls": address, "ASPNETCORE_CONTENTROOT": str(ROOT / "src/Huzstudio.Platform.Api")}
    process = await asyncio.create_subprocess_exec(
        "dotnet", str(ROOT / "src/Huzstudio.Platform.Api/bin/Release/net10.0/Huzstudio.Platform.Api.dll"),
        cwd=ROOT, env=env, stdout=asyncio.subprocess.PIPE, stderr=asyncio.subprocess.STDOUT, start_new_session=True)
    async def drain():
        while await process.stdout.readline():
            pass
    output = asyncio.create_task(drain())
    try:
        async def ready():
            for _ in range(100):
                if process.returncode is not None:
                    raise AssertionError("Local host exited before readiness")
                try:
                    result = await asyncio.to_thread(get, address + "/health/ready")
                    if result != {"status": "healthy"}:
                        raise AssertionError("Unexpected readiness body")
                    return
                except (urllib.error.URLError, ConnectionError):
                    await asyncio.sleep(0.1)
            raise AssertionError("Local readiness deadline exceeded")
        await asyncio.wait_for(ready(), 20)
        assert await asyncio.to_thread(get, address + "/health/live") == {"status": "healthy"}
        missing = await asyncio.to_thread(get, address + "/missing", 404)
        assert missing["code"] == "resource_not_found"
        # More than the business quota: probes must stay available.
        for _ in range(305):
            assert await asyncio.to_thread(get, address + "/health/ready") == {"status": "healthy"}
        os.killpg(process.pid, signal.SIGTERM)
        await asyncio.wait_for(process.wait(), 12)
        if process.returncode != 0:
            raise AssertionError("Local host did not shut down cleanly")
        print("Loopback readiness/liveness, trace/error, probe isolation and SIGTERM shutdown passed.")
    finally:
        if process.returncode is None:
            os.killpg(process.pid, signal.SIGKILL)
            await process.wait()
        await output


if __name__ == "__main__":
    asyncio.run(main())

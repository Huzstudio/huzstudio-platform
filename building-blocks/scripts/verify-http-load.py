"""Bounded loopback Kestrel smoke test, not a production capacity benchmark."""

import asyncio
from concurrent.futures import ThreadPoolExecutor
import json
import math
import os
import signal
import time
import urllib.error
import urllib.request
from verify import ROOT


def request(url):
    started = time.perf_counter()
    try:
        with urllib.request.urlopen(url, timeout=5) as response:
            body = response.read()
            if json.loads(body)["state"] != "ready":
                raise AssertionError("Invalid smoke response")
            status = response.status
    except urllib.error.HTTPError as error:
        status = error.code
        if status != 429:
            raise
        body = json.loads(error.read())
        if body["code"] != "rate_limit_exceeded" or "X-Trace-Id" not in error.headers:
            raise AssertionError("Invalid quota response")
    return status, (time.perf_counter() - started) * 1000


async def main():
    process = await asyncio.create_subprocess_exec(
        "dotnet", "run", "--project", "samples/Api.Sample", "-c", "Release", "--no-build", "--no-restore",
        cwd=ROOT, stdout=asyncio.subprocess.PIPE, stderr=asyncio.subprocess.STDOUT,
        env={**os.environ, "DOTNET_NOLOGO": "true"}, start_new_session=True,
    )
    drain = None
    try:
        async def address():
            while True:
                line = await process.stdout.readline()
                if not line:
                    raise AssertionError("Smoke host exited before startup")
                value = line.decode().strip()
                if value.startswith("HUZSTUDIO_SMOKE_ADDRESS="):
                    return value.split("=", 1)[1]
        base = await asyncio.wait_for(address(), timeout=20)
        if not base.startswith("http://127.0.0.1:"):
            raise AssertionError("Smoke host must bind only loopback")
        async def discard_output():
            while await process.stdout.readline():
                pass
        drain = asyncio.create_task(discard_output())
        url = base + "/sample/v1/ping"
        def exercise():
            with ThreadPoolExecutor(max_workers=8) as executor:
                baseline = list(executor.map(request, [url] * 100))
            if any(status != 200 for status, _ in baseline):
                raise AssertionError("Baseline requests must succeed")
            times = sorted(elapsed for _, elapsed in baseline)
            p95 = times[math.ceil(len(times) * 0.95) - 1]
            # Generous regression alarm for a tiny local response, not a product SLO.
            if p95 > 1000:
                raise AssertionError(f"Loopback p95 exceeded smoke budget: {p95:.1f} ms")
            oversized = urllib.request.Request(url, headers={"X-Synthetic": "x" * 20_000})
            try:
                with urllib.request.urlopen(oversized, timeout=5):
                    raise AssertionError("Kestrel accepted oversized headers")
            except urllib.error.HTTPError as error:
                if error.code not in (400, 431):
                    raise
            with ThreadPoolExecutor(max_workers=32) as executor:
                burst = list(executor.map(request, [url] * 400))
            rejected = sum(status == 429 for status, _ in burst)
            if rejected == 0 or any(status not in (200, 429) for status, _ in burst):
                raise AssertionError("Burst must trigger quota without server errors")
            print(f"Kestrel smoke: baseline=100, concurrency=8, p95={p95:.1f}ms; burst=400, rejected={rejected}")
        await asyncio.to_thread(exercise)
    finally:
        if process.returncode is None:
            os.killpg(process.pid, signal.SIGTERM)
            try:
                await asyncio.wait_for(process.wait(), timeout=10)
            except asyncio.TimeoutError:
                os.killpg(process.pid, signal.SIGKILL)
                await process.wait()
        if drain:
            await drain


if __name__ == "__main__":
    asyncio.run(main())

"""Exercise the production Dockerfile and preserve non-shell environment names at PID 1."""
import json
import subprocess
import time
import urllib.request
import uuid
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
name = 'backend-entrypoint-' + uuid.uuid4().hex[:12]
image = 'huzstudio-backend-entrypoint:' + uuid.uuid4().hex[:12]
settings = {f'Operations__Services__{service}': 'https://synthetic.invalid/' for service in
            ('huzstudio-platform-api', 'huzstudio-identity-public', 'huzstudio-identity-admin')}


def run(*args):
    return subprocess.run(args, cwd=ROOT, check=True, capture_output=True, timeout=600).stdout


try:
    run('docker', 'build', '-f', 'Dockerfile.backend', '--tag', image, '.')
    arguments = ['docker', 'run', '--detach', '--name', name, '--read-only', '--tmpfs', '/tmp',
                 '--publish', '127.0.0.1::8080', '--env', 'DOTNET_ENVIRONMENT=Development',
                 '--env', 'ApiProtection__RequireHttps=false', '--env', 'Urls=http://0.0.0.0:8080']
    for key, value in settings.items():
        arguments.extend(['--env', key + '=' + value])
    run(*arguments, image)
    details = json.loads(run('docker', 'inspect', name))[0]
    assert details['Config']['Entrypoint'] == ['/app/huzstudio-backend']
    assert details['Config']['User'] not in ('', '0', 'root')
    port = details['NetworkSettings']['Ports']['8080/tcp'][0]['HostPort']
    opener = urllib.request.build_opener(urllib.request.ProxyHandler({}))
    for _ in range(100):
        try:
            with opener.open(f'http://127.0.0.1:{port}/health/ready', timeout=1) as response:
                if response.status == 200:
                    break
        except OSError:
            pass
        time.sleep(.1)
    else:
        raise RuntimeError('Native backend apphost did not become ready')
    environment = dict(item.split(b'=', 1) for item in run('docker', 'exec', name, 'cat', '/proc/1/environ').split(b'\0') if b'=' in item)
    assert all(environment.get(key.encode()) == value.encode() for key, value in settings.items())
    run('docker', 'stop', '--time', '15', name)
    assert json.loads(run('docker', 'inspect', name))[0]['State']['ExitCode'] == 0
    print('Production Dockerfile: native PID 1 preserves all hyphenated service settings; readiness, non-root and graceful stop passed.')
finally:
    subprocess.run(['docker', 'rm', '--force', name], capture_output=True)

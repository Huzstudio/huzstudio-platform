"""Configure live API monitoring after Grafana is ready; keep credentials on the host."""
import base64
import fcntl
import http.client
import json
import os
from pathlib import Path
import shutil
import socket
import ssl
import subprocess
import time

ROOT = Path('/etc/huzstudio/monitoring')
RUNTIME = Path('/etc/huzstudio/runtime')
CA = '/etc/huzstudio/ca/backend-ca.pem'
COMPOSE = ['docker', 'compose', '--env-file', str(RUNTIME / 'images.env'), '--profile', 'applications', '-f', '/opt/huzstudio/backend/compose.yaml']


def grafana(method, path, payload=None, token=None):
    connection = http.client.HTTPSConnection('grafana.monitoring.huzstudio.internal', 13030, context=ssl.create_default_context(cafile=CA), timeout=10)
    connection.sock = connection._context.wrap_socket(socket.create_connection(('127.0.0.1', 13030), timeout=10), server_hostname='grafana.monitoring.huzstudio.internal')
    secret = (ROOT / 'grafana-admin-password').read_text().strip()
    auth = 'Bearer ' + token if token else 'Basic ' + base64.b64encode(('bootstrap:' + secret).encode()).decode()
    connection.request(method, path, body=json.dumps(payload).encode() if payload is not None else None, headers={'Authorization': auth, 'Content-Type': 'application/json'})
    response = connection.getresponse()
    body = response.read()
    connection.close()
    if response.status >= 300:
        raise RuntimeError('Grafana provisioning failed with HTTP ' + str(response.status))
    return json.loads(body)


def health(port):
    result = subprocess.run(['curl', '--noproxy', '*', '--silent', '--fail', '--max-time', '4', '--cacert', CA, '--resolve', f'api.huzstudio.com:{port}:127.0.0.1', f'https://api.huzstudio.com:{port}/health/ready'], capture_output=True)
    return result.returncode == 0


def update(path, settings):
    lines = [line for line in path.read_text().splitlines() if line.partition('=')[0] not in settings]
    lines.extend(name + '=' + value for name, value in settings.items())
    temporary = path.with_suffix('.monitoring-tmp')
    temporary.write_text('\n'.join(lines) + '\n')
    temporary.chmod(0o600)
    temporary.replace(path)


def main():
    if os.geteuid() != 0:
        raise SystemExit('Run as root on backend host.')
    os.umask(0o077)
    for attempt in range(30):
        try:
            grafana('GET', '/api/health')
            break
        except (OSError, http.client.HTTPException, RuntimeError):
            time.sleep(2)
    else:
        raise RuntimeError('Grafana did not become ready; API configuration unchanged.')
    with open('/run/lock/huzstudio-deploy.lock', 'w') as lock:
        fcntl.flock(lock, fcntl.LOCK_EX)
        token_path = ROOT / 'grafana-read-token'
        if not token_path.exists():
            accounts = grafana('GET', '/api/serviceaccounts/search?query=huzstudio-admin-readonly')
            found = [account for account in accounts['serviceAccounts'] if account['name'] == 'huzstudio-admin-readonly']
            account = found[0] if found else grafana('POST', '/api/serviceaccounts', {'name': 'huzstudio-admin-readonly', 'role': 'Viewer'})
            if account['role'] != 'Viewer':
                raise RuntimeError('Existing service account is not read-only.')
            result = grafana('POST', f"/api/serviceaccounts/{account['id']}/tokens", {'name': 'admin-api-readonly', 'secondsToLive': 0})
            token_path.write_text(result['key'])
            token_path.chmod(0o600)
        backup = ROOT / ('runtime-backup-' + str(time.time_ns()))
        backup.mkdir(mode=0o700)
        settings = {'Operations__TelemetryEnabled': 'true', 'Operations__OtlpEndpoint': 'https://otlp.monitoring.huzstudio.internal:4318'}
        for service, port in [('public', 8441), ('platform', 8440), ('admin', 8442)]:
            target = RUNTIME / (service + '.env')
            shutil.copy2(target, backup / target.name)
            service_settings = dict(settings)
            service_settings['Platform__ServiceName'] = {'public': 'huzstudio-identity-public', 'platform': 'huzstudio-platform-api', 'admin': 'huzstudio-identity-admin'}[service]
            if service == 'admin':
                service_settings.update({'Operations__GrafanaOrigin': 'https://grafana.monitoring.huzstudio.internal:3000', 'Operations__GrafanaReadToken': token_path.read_text().strip(), 'Operations__Services__huzstudio-platform-api': 'https://platform.backend.huzstudio.com:8443', 'Operations__Services__huzstudio-identity-public': 'https://public.backend.huzstudio.com:8443', 'Operations__Services__huzstudio-identity-admin': 'https://admin.backend.huzstudio.com:8443'})
            update(target, service_settings)
            subprocess.run(COMPOSE + ['up', '-d', '--no-deps', service], check=True, stdout=subprocess.DEVNULL)
            for attempt in range(40):
                time.sleep(2)
                if health(port):
                    print(service + ': telemetry enabled and HTTPS readiness passed.', flush=True)
                    break
            else:
                shutil.copy2(backup / target.name, target)
                subprocess.run(COMPOSE + ['up', '-d', '--no-deps', service], check=True, stdout=subprocess.DEVNULL)
                raise RuntimeError(service + ' failed readiness; previous configuration restored.')
    print('Monitoring configuration applied; private runtime backups retained.')


if __name__ == '__main__':
    main()

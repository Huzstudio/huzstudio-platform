"""Read-only acceptance checks; prints counts/status only, never logs or credentials."""
import json
import re
from pathlib import Path
import subprocess
import time
from urllib.parse import urlencode

from configure import ROOT, grafana, health

SERVICES = ['huzstudio-platform-api', 'huzstudio-identity-public', 'huzstudio-identity-admin']
TOKEN = (ROOT / 'grafana-read-token').read_text().strip()


def query(expression):
    result = grafana('GET', '/api/datasources/proxy/uid/prometheus/api/v1/query?' + urlencode({'query': expression}), token=TOKEN)
    if result.get('status') != 'success':
        raise RuntimeError('Prometheus query failed.')
    return result['data']['result']


def generate_traffic():
    for port, path in [(8440, '/locations/v1/entries?kind=country&pageSize=1'), (8441, '/auth/v1/challenge'), (8442, '/admin-auth/v1/challenge')]:
        for attempt in range(3):
            result = subprocess.run(['curl', '--noproxy', '*', '--silent', '--fail', '--max-time', '5', '--cacert', '/etc/huzstudio/ca/backend-ca.pem', '--resolve', f'api.huzstudio.com:{port}:127.0.0.1', f'https://api.huzstudio.com:{port}' + path], capture_output=True)
            if result.returncode:
                raise RuntimeError('Safe live API request failed.')


def verify():
    for port in (8440, 8441, 8442):
        if not health(port):
            raise RuntimeError('API readiness failed.')
    print('Three APIs: verified private TLS and readiness 200.')
    for service in SERVICES:
        for metric in ['huzstudio_process_memory_bytes', 'huzstudio_process_cpu_ratio', 'huzstudio_service_ready', 'huzstudio_database_bytes', 'huzstudio_database_connections', 'huzstudio_database_available', 'huzstudio_http_requests_total', 'huzstudio_http_duration_seconds_bucket']:
            values = query(metric + '{service_name="' + service + '"}')
            if not values:
                raise RuntimeError(service + ': missing ' + metric)
            if metric.endswith(('memory_bytes', 'database_bytes')) and not any(float(value['value'][1]) > 0 for value in values):
                raise RuntimeError(service + ': invalid resource sample.')
            if metric.endswith(('database_available', 'service_ready')) and not all(float(value['value'][1]) == 1 for value in values):
                raise RuntimeError(service + ': unhealthy sample.')
        logs = grafana('GET', '/api/datasources/proxy/uid/loki/loki/api/v1/query_range?' + urlencode({'query': '{service_name="' + service + '"}', 'since': '15m', 'limit': '5'}), token=TOKEN)
        count = sum(len(stream['values']) for stream in logs['data']['result'])
        if not count:
            raise RuntimeError(service + ': no real operation logs.')
        print(service + ': HTTP histogram/counter, CPU/memory/readiness, own DB metrics and real logs present.')
    rules = grafana('GET', '/api/datasources/proxy/uid/prometheus/api/v1/rules?type=alert', token=TOKEN)
    groups = [group for group in rules['data']['groups'] if group['name'] == 'huzstudio-platform']
    rules = [rule for group in groups for rule in group['rules']]
    if len(rules) != 21 or any(rule['health'] != 'ok' for rule in rules):
        raise RuntimeError('Expected 21 healthy evaluated alert rules.')
    print('21 Prometheus alert rules: valid and evaluated; firing=' + str(sum(rule['state'] == 'firing' for rule in rules)))
    try:
        grafana('GET', '/api/serviceaccounts/search', token=TOKEN)
    except RuntimeError as error:
        if '403' not in str(error):
            raise
    else:
        raise RuntimeError('Viewer credential unexpectedly has account administration access.')
    print('Viewer token: datasource queries allowed; service-account administration denied (403).')
    settings = json.loads(subprocess.check_output(['docker', 'inspect', 'huzstudio-monitoring-grafana-1', 'huzstudio-monitoring-prometheus-1', 'huzstudio-monitoring-loki-1', 'huzstudio-monitoring-collector-1']))
    images = re.findall(r'^\s+image: (\S+)', Path('/opt/huzstudio/monitoring/compose.yaml').read_text(), re.MULTILINE)
    if len(images) != 4 or any(not re.search(r'@sha256:[0-9a-f]{64}$', image) for image in images):
        raise RuntimeError('Monitoring images must be pinned by digest.')
    expected_ids = {subprocess.check_output(['docker', 'image', 'inspect', '--format', '{{.Id}}', image], text=True).strip() for image in images}
    if {container['Image'] for container in settings} != expected_ids:
        raise RuntimeError('Running images differ from pinned image IDs.')
    for container in settings:
        limits = container['HostConfig']
        if not limits['ReadonlyRootfs'] or not limits['Memory'] or not limits['NanoCpus'] or limits['CapDrop'] != ['ALL']:
            raise RuntimeError('Monitoring container isolation/limits are missing.')
        if container['State'].get('OOMKilled') or container['RestartCount']:
            raise RuntimeError('Monitoring container restarted or was OOM-killed.')
        for bindings in (container['NetworkSettings']['Ports'] or {}).values():
            if bindings and any(binding['HostIp'] != '127.0.0.1' for binding in bindings):
                raise RuntimeError('Unexpected public monitoring port.')
    print('Monitoring: resource limits, no OOM/automatic restarts and no public port binding verified.')


if __name__ == '__main__':
    generate_traffic()
    time.sleep(12)
    generate_traffic()
    time.sleep(6)
    verify()

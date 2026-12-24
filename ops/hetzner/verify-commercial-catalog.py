"""Read-only private TLS catalog probe on the backend host; never writes Polar state."""
import base64
import hashlib
import hmac
import json
import os
from pathlib import Path
import subprocess
import sys
import time
import uuid

sys.path.insert(0, '/opt/huzstudio/backend')
from preflight import read_env


def main():
    if os.geteuid() != 0:
        raise SystemExit('Run with sudo on the backend host.')
    values = read_env(Path('/etc/huzstudio/runtime/dine.env'))
    key = base64.b64decode(values['Management__DineSigningKey'], validate=True)
    actor = str(uuid.uuid4())
    results = {}
    for route in ('catalog/products', 'discounts?page=1', 'catalog/commands?page=1'):
        path = '/internal/admin/v1/dine/billing/' + route
        timestamp = str(int(time.time()))
        signature = hmac.new(key, f'dine-management.read\n{actor}\n{timestamp}\nGET\n{path}'.encode(), hashlib.sha256).hexdigest().upper()
        command = ['curl', '--noproxy', '*', '--silent', '--show-error', '--connect-timeout', '2', '--max-time', '12',
                   '--cacert', '/etc/huzstudio/ca/backend-ca.pem', '--resolve', 'dine.backend.huzstudio.com:8445:127.0.0.1',
                   '--write-out', '\n%{http_code}', '--header', 'X-Dine-Actor: ' + actor,
                   '--header', 'X-Dine-Time: ' + timestamp, '--header', 'X-Dine-Signature: ' + signature,
                   'https://dine.backend.huzstudio.com:8445' + path]
        reply = subprocess.run(command, capture_output=True, text=True, timeout=15)
        body, _, status = reply.stdout.rpartition('\n')
        if reply.returncode or status != '200':
            raise SystemExit('Catalog read failed for ' + route.split('?')[0] + ': ' + status + '; private diagnostics suppressed.')
        data = json.loads(body)
        if not isinstance(data.get('items'), list):
            raise SystemExit('Invalid catalog response.')
        if route == 'catalog/products' and len(data['items']) != 2:
            raise SystemExit('Expected two configured Dine products.')
        results[route.split('?')[0]] = {'status': 200, 'items': len(data['items'])}
    print('Private TLS and signed catalog reads verified: ' + json.dumps(results))


if __name__ == '__main__':
    main()

"""Read-only private HTTPS probe; requires the backend host's root-only runtime key."""
import hashlib
import hmac
import json
import os
from pathlib import Path
import subprocess
import time
import uuid
import base64

from preflight import read_env


def main():
    if os.geteuid() != 0:
        raise SystemExit('Run with sudo on the backend host')
    values = read_env(Path('/etc/huzstudio/runtime/dine.env'))
    key = base64.b64decode(values['Management__DineSigningKey'], validate=True)
    # This is a service transport probe, not an admin session or a customer identity.
    probe_actor = str(uuid.uuid4())

    def request(path, signed):
        args = ['curl', '--noproxy', '*', '--silent', '--show-error', '--connect-timeout', '2', '--max-time', '6',
                '--cacert', '/etc/huzstudio/ca/backend-ca.pem', '--resolve', 'dine.backend.huzstudio.com:8445:127.0.0.1',
                '--write-out', '\n%{http_code}', 'https://dine.backend.huzstudio.com:8445' + path]
        if signed:
            timestamp = str(int(time.time()))
            message = f'dine-management.read\n{probe_actor}\n{timestamp}\nGET\n{path}'
            signature = hmac.new(key, message.encode(), hashlib.sha256).hexdigest().upper()
            for name, value in [('X-Dine-Actor', probe_actor), ('X-Dine-Time', timestamp), ('X-Dine-Signature', signature)]:
                args.extend(['--header', name + ': ' + value])
        result = subprocess.run(args, capture_output=True, text=True, timeout=8)
        if result.returncode:
            raise RuntimeError('Private HTTPS request failed; diagnostics suppressed')
        body, _, status = result.stdout.rpartition('\n')
        return int(status), body

    prefix = '/internal/admin/v1/dine/'
    status, _ = request(prefix + 'businesses', False)
    if status != 401:
        raise RuntimeError(f'Unsigned management request returned unexpected status {status}')
    counts = {}
    for route in ('businesses', 'issues'):
        status, text = request(prefix + route, True)
        if status != 200:
            raise RuntimeError(f'Signed {route} request returned status {status}')
        value = json.loads(text)
        counts[route] = len(value['items'])
        if route == 'businesses' and value['items']:
            identifier = str(uuid.UUID(value['items'][0]['id']))
            detail_status, detail = request(prefix + 'businesses/' + identifier, True)
            if detail_status != 200 or json.loads(detail)['business']['id'] != identifier:
                raise RuntimeError('Business detail probe failed')
            counts['detail'] = 'passed'
    print('Private TLS verified; unsigned=401; signed businesses=200, issues=200; ' + json.dumps(counts))


if __name__ == '__main__':
    main()

"""Isolated real PostgreSQL restart/ownership/reset proof; never uses the daily state."""
import http.cookiejar
import json
from pathlib import Path
import secrets
import socket
import subprocess
import sys
import tempfile
import time
import urllib.request

from local.environment import ROOT, load


def run(*args):
    result = subprocess.run([sys.executable, 'scripts/dev.py', *args], cwd=ROOT, capture_output=True, text=True, timeout=180)
    if result.returncode:
        detail = next((line for line in result.stderr.splitlines() if line.startswith(('Local command failed:', 'Database ', 'Port conflict', 'Local service'))), 'private diagnostics suppressed')
        raise RuntimeError('Persistent local lifecycle verification failed: ' + detail)
    return result.stdout


def main():
    sockets = []
    for base in range(5601, 5900, 4):
        try:
            for port in range(base, base + 4):
                item = socket.socket(); item.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1); sockets.append(item); item.bind(('127.0.0.1', port))
            break
        except OSError:
            for item in sockets: item.close()
            sockets = []
    else: raise RuntimeError('No isolated local port range available')
    for item in sockets: item.close()
    with tempfile.TemporaryDirectory(prefix='huzstudio-persistence-') as directory:
        state = Path(directory) / 'state'
        args = ['--state', str(state), '--base-port', str(base), '--without-telemetry', '--without-frontend']
        try:
            run('up', *args)
            settings = load(state / 'settings.json')
            initial_keys = settings['management_key'], settings['platform_key']
            cookie = http.cookiejar.CookieJar()
            client = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(cookie), urllib.request.ProxyHandler({}))
            origin = 'http://127.0.0.1:' + str(settings['ports']['public'])
            def request(path, data=None, csrf=None):
                headers = {'Content-Type': 'application/json'}
                if csrf: headers['X-CSRF-Token'] = csrf
                req = urllib.request.Request(origin + path, None if data is None else json.dumps(data).encode(), headers)
                with client.open(req, timeout=10) as response:
                    body = response.read()
                    return response.status, json.loads(body) if body else None
            email = secrets.token_hex(10) + '@example.invalid'
            password = 'Synthetic-Local!9-' + secrets.token_hex(16)
            assert request('/auth/v1/registrations', {'email': email, 'password': password, 'firstName': 'Persistent', 'lastName': 'Fixture'})[0] == 202
            mailbox = state / 'public/identity/mailbox'
            for _ in range(100):
                messages = [json.loads(file.read_text()) for file in mailbox.glob('*.json')]
                message = next((item for item in messages if item.get('Email') == email), None)
                if message: break
                time.sleep(.1)
            else: raise RuntimeError('Private confirmation mailbox missing')
            assert request('/auth/v1/email-confirmations', {'userId': message['UserId'], 'token': message['Token'], 'password': password})[0] == 204
            csrf = request('/auth/v1/csrf')[1]['token']
            assert request('/auth/v1/sessions', {'email': email, 'password': password}, csrf)[0] == 204
            assert request('/auth/v1/profile')[1]['firstName'] == 'Persistent'
            keys_before = {str(file.relative_to(state)): file.read_bytes() for file in state.rglob('*') if file.is_file() and ('key-' in file.name or file.suffix == '.pfx')}
            assert keys_before
            run('up', *args)  # idempotent while active
            run('down', *args)
            run('up', *args)
            settings_after = load(state / 'settings.json')
            assert initial_keys == (settings_after['management_key'], settings_after['platform_key'])
            assert request('/auth/v1/profile')[1]['firstName'] == 'Persistent'
            assert all((state / path).read_bytes() == data for path, data in keys_before.items())
            for realm, info in settings['realms'].items():
                sql = f"SELECT rolname FROM pg_roles WHERE rolname='identity_{realm}_runtime' AND NOT rolsuper AND NOT rolcreatedb AND NOT rolcreaterole;"
                result = subprocess.run(['docker', 'exec', '-i', info['container'], 'psql', '-U', 'postgres', '-d', 'identity_' + realm, '-At'], input=sql, capture_output=True, text=True, check=True)
                assert result.stdout.strip() == 'identity_' + realm + '_runtime'
            print('Persistent local proof passed: idempotent startup, distinct restricted runtime roles, DB/profile, key files and signed-in cookie survive down/up.')
        finally:
            if (state / 'settings.json').exists():
                run('reset', *args, '--confirm', 'DELETE-LOCAL-DATA')
                assert not (state / 'settings.json').exists()
                print('Explicit reset removed only the isolated verification environment.')


if __name__ == '__main__':
    main()

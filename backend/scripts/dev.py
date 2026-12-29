"""Persistent local development lifecycle; never adopts existing processes or temporary test databases."""
import argparse
import fcntl
import json
import os
from pathlib import Path
import shutil
import signal
import socket
import subprocess
import sys
import time

from local.environment import ROOT, REALMS, alive, command, database, host, identity, initialize, load, private_directory, save, spawn, wait_ready


def stop(state, settings, processes):
    for name, record in list(processes.items()):
        if alive(record):
            os.kill(record['pid'], signal.SIGTERM)
            for _ in range(150):
                if not alive(record):
                    break
                time.sleep(.1)
            else:
                raise RuntimeError('Owned process did not stop; no force kill performed')
        processes.pop(name, None)
        save(state / 'processes.json', processes)
    for values in settings['realms'].values():
        result = subprocess.run(['docker', 'inspect', values['container']], capture_output=True, text=True)
        if result.returncode == 0:
            details = json.loads(result.stdout)[0]
            if details['Config'].get('Labels', {}).get('huzstudio.local.owner') != str(state):
                raise RuntimeError('Database container ownership mismatch')
            command(['docker', 'stop', '--time', '15', values['container']])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('action', choices=['up', 'down', 'status', 'logs', 'bootstrap', 'import-locations', 'reset'])
    parser.add_argument('--state', type=Path, default=Path.home() / '.local/share/huzstudio/development')
    parser.add_argument('--base-port', type=int, default=5301, help='First initialization only; public/platform/admin/panel use four consecutive ports')
    parser.add_argument('--frontend', type=Path, default=ROOT.parent / 'apps' / 'admin')
    parser.add_argument('--service', choices=[*REALMS, 'frontend'], default='admin')
    parser.add_argument('--snapshot', type=Path, help='Prepared GeoNames snapshot directory for explicit import-locations')
    parser.add_argument('--email', help='Explicit bootstrap invitation address; no password is seeded')
    parser.add_argument('--confirm', help='Required for reset: DELETE-LOCAL-DATA')
    parser.add_argument('--without-frontend', action='store_true', help='API-only verification; daily startup includes the panel by default')
    parser.add_argument('--without-telemetry', action='store_true')
    options = parser.parse_args()
    if options.base_port < 1024 or options.base_port > 65532:
        parser.error('choose four non-privileged ports')
    if options.action == 'reset' and options.confirm != 'DELETE-LOCAL-DATA':
        parser.error('reset requires --confirm DELETE-LOCAL-DATA')
    state = options.state.expanduser().absolute()
    private_directory(state)
    lockpath = state / '.lock'
    fd = os.open(lockpath, os.O_WRONLY | os.O_CREAT | os.O_NOFOLLOW, 0o600)
    with os.fdopen(fd, 'w') as lock:
        fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        settings = initialize(state, options.base_port, options.frontend.absolute())
        path = state / 'processes.json'
        processes = load(path) if path.exists() else {}
        if options.action == 'status':
            for name in [*REALMS, 'frontend']:
                print(name + ': ' + ('running (owned)' if alive(processes.get(name)) else 'stopped'))
            return
        if options.action == 'logs':
            # Logs stay private; explicit operator access, never default task output.
            logfile = state / (options.service + '.log')
            if logfile.is_symlink() or not logfile.is_file():
                raise RuntimeError('No owned log file')
            subprocess.run(['tail', '-n', '100', str(logfile)], check=True)
            return
        if options.action in ('down', 'reset'):
            stop(state, settings, processes)
            if options.action == 'reset':
                for values in settings['realms'].values():
                    volume = json.loads(command(['docker', 'volume', 'inspect', values['container'] + '-data']))[0]
                    if volume.get('Labels', {}).get('huzstudio.local.owner') != str(state):
                        raise RuntimeError('Database volume ownership mismatch; reset refused')
                    command(['docker', 'rm', values['container']])
                    command(['docker', 'volume', 'rm', values['container'] + '-data'])
                # Keep root/lock inode to avoid concurrent lifecycle operations using a replaced lock.
                for item in state.iterdir():
                    if item.name == '.lock':
                        continue
                    if item.is_dir() and not item.is_symlink(): shutil.rmtree(item)
                    else: item.unlink()
                print('Only this environment data and private keys were reset.')
            else:
                print('Stopped owned API/frontend processes and databases; data/private keys retained. Shared telemetry retained.')
            return
        command(['docker', 'info', '--format', '{{.ServerVersion}}'])
        if options.action == 'up':
            ports = dict(settings['ports'])
            if not options.without_frontend: ports['frontend'] = settings['frontend_port']
            for name, port in ports.items():
                if alive(processes.get(name)):
                    continue
                with socket.socket() as probe:
                    probe.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
                    try: probe.bind(('127.0.0.1', port))
                    except OSError: raise RuntimeError('Port conflict; unrelated service retained: ' + str(port)) from None
            command(['dotnet', 'restore', 'Huzstudio.Platform.sln', '--locked-mode'])
            command(['dotnet', 'build', 'Huzstudio.Platform.sln', '-c', 'Release', '--no-restore'])
            if not options.without_telemetry:
                command(['docker', 'compose', '-f', 'ops/observability/compose.yml', '-p', 'huzstudio-telemetry-local', 'up', '-d'])
        for realm in REALMS:
            if options.action == 'bootstrap' and realm != 'admin' or options.action == 'import-locations' and realm != 'platform':
                continue
            info = settings['realms'][realm]
            base = database(state, realm, info)
            connection = base + f"Username=identity_{realm}_runtime;Password={info['runtime_password']}"
            args, env = host(state, settings, realm, connection)
            if options.action == 'import-locations':
                if options.snapshot is None: parser.error('import-locations requires --snapshot')
                env['Organizations__MigrationConnectionString'] = base + f"Username=identity_platform_owner;Password={info['owner_password']}"
                print(command(args + ['--import-locations', str(options.snapshot.expanduser().absolute())], env=env, timeout=1200))
                return
            if options.action == 'bootstrap':
                if not options.email or options.email.count('@') != 1 or any(char.isspace() for char in options.email):
                    parser.error('bootstrap requires a valid --email')
                env['AdminBootstrap__Email'] = options.email
                command(args + ['--bootstrap'], env=env)
                print('Root invitation created in the private admin mailbox; choose password through /activate. Repeated bootstrap is rejected.')
                return
            if alive(processes.get(realm)):
                print(realm + ': already running; no live schema migration performed')
                continue
            migrator = dict(env)
            key = 'Organizations__MigrationConnectionString' if realm == 'platform' else 'Identity__MigrationConnectionString'
            migrator[key] = base + f"Username=identity_{realm}_owner;Password={info['owner_password']}"
            command(args + ['--migrate'], env=migrator)
            processes[realm] = spawn(state, realm, args, env)
            save(path, processes)
            wait_ready(settings['ports'][realm])
            print(realm + ': ready')
        if options.without_frontend:
            print('API-only startup complete; existing frontend process retained if present.')
            return
        if not alive(processes.get('frontend')):
            frontend = Path(settings['frontend'])
            if frontend == ROOT.parent / 'huzstudio-admin' and not frontend.exists():
                frontend = ROOT.parent / 'apps' / 'admin'
            if not (frontend / 'package-lock.json').is_file():
                raise RuntimeError('Frontend checkout missing; APIs retained. Pass --frontend on first initialization.')
            command(['npm', 'ci'], cwd=frontend)
            command(['npm', 'run', 'build'], cwd=frontend)
            env = {key: value for key, value in os.environ.items() if key in ('PATH', 'HOME', 'TMPDIR', 'LANG')}
            env.update({'PORT': str(settings['frontend_port']), 'HOSTNAME': '127.0.0.1', 'ADMIN_APP_ORIGIN': f"http://localhost:{settings['frontend_port']}", 'ADMIN_BACKEND_ORIGIN': f"http://127.0.0.1:{settings['ports']['admin']}", 'ADMIN_LOCAL_BACKEND': 'true'})
            processes['frontend'] = spawn(state, 'frontend', ['node', str(frontend / '.next/standalone/server.js')], env, frontend)
            save(path, processes)
            wait_ready(settings['frontend_port'], '/login')
        print('Panel: http://localhost:' + str(settings['frontend_port']) + '/login')
        print('Private persistent state: ' + str(state))
        print('Local delivery only; external email/R2 and Turnstile are not implicitly enabled.')


if __name__ == '__main__':
    try:
        main()
    except (RuntimeError, OSError, ValueError, subprocess.TimeoutExpired) as error:
        # Never print settings or subprocess output; owned partial startup can be inspected/stopped.
        if isinstance(error, RuntimeError): print(str(error), file=sys.stderr)
        else: print('Local lifecycle failed; private diagnostics suppressed. Use status/down.', file=sys.stderr)
        raise SystemExit(1)

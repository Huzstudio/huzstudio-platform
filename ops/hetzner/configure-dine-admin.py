"""Configure the existing AdminApi → Dine read integration without exposing secrets."""
import argparse
import base64
from datetime import datetime, timezone
import fcntl
import os
from pathlib import Path
import secrets
import shutil
import tempfile

from preflight import read_env

ORIGIN = 'https://dine.backend.huzstudio.com:8443/'
KEY = 'Management__DineSigningKey'
ADDRESS = 'Management__DineBaseUrl'


def configuration(admin, dine):
    existing = {value for value in (admin.get(KEY), dine.get(KEY)) if value}
    if len(existing) > 1:
        raise RuntimeError('Existing Dine management keys differ; refusing implicit rotation')
    key = next(iter(existing), None) or base64.b64encode(secrets.token_bytes(48)).decode()
    if len(base64.b64decode(key, validate=True)) < 32:
        raise RuntimeError('Dine management key must contain at least 32 random bytes')
    other_keys = {value for values in (admin, dine) for name, value in values.items()
                  if name != KEY and any(part in name.lower() for part in ('key', 'secret', 'password', 'token'))}
    if key in other_keys:
        raise RuntimeError('Dine management must use an independent key')
    if admin.get(ADDRESS) not in (None, ORIGIN):
        raise RuntimeError('Unexpected existing Dine management origin; refusing replacement')
    return {'admin': {KEY: key, ADDRESS: ORIGIN}, 'dine': {KEY: key}}


def updated(text, additions):
    lines = [line for line in text.splitlines() if line.partition('=')[0] not in additions]
    return '\n'.join(lines) + '\n' + ''.join(f'{name}={value}\n' for name, value in additions.items())


def replace(path, text):
    descriptor, temporary = tempfile.mkstemp(prefix='.' + path.name + '.', dir=path.parent)
    try:
        with os.fdopen(descriptor, 'w') as stream:
            stream.write(text)
            stream.flush()
            os.fsync(stream.fileno())
        os.chown(temporary, 0, 0)
        os.chmod(temporary, 0o600)
        os.replace(temporary, path)
    finally:
        if os.path.exists(temporary):
            os.unlink(temporary)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--apply', action='store_true', help='Apply with root-only rollback copies; otherwise verify only')
    args = parser.parse_args()
    if os.geteuid() != 0:
        raise SystemExit('Run with sudo on the backend host')
    os.umask(0o077)
    with open('/run/lock/huzstudio-deploy.lock', 'a') as lock:
        fcntl.flock(lock, fcntl.LOCK_EX)
        paths = {realm: Path('/etc/huzstudio/runtime') / (realm + '.env') for realm in ('admin', 'dine')}
        values = {realm: read_env(path) for realm, path in paths.items()}
        additions = configuration(values['admin'], values['dine'])
        changed = [realm for realm in paths if any(values[realm].get(name) != value for name, value in additions[realm].items())]
        if not changed:
            print('Dine management origin, independent matching keys and root:0600 runtime files verified; unchanged.')
            return
        if not args.apply:
            raise SystemExit('Dine management is not configured; use --apply to create the independent key and origin.')
        backup = Path('/var/lib/huzstudio/deploy') / ('dine-admin-' + datetime.now(timezone.utc).strftime('%Y%m%dT%H%M%SZ') + '-' + secrets.token_hex(3))
        backup.mkdir(mode=0o700)
        original = {realm: paths[realm].read_text() for realm in changed}
        for realm in changed:
            shutil.copy2(paths[realm], backup / paths[realm].name)
        try:
            for realm in changed:
                replace(paths[realm], updated(original[realm], additions[realm]))
            current = {realm: read_env(path) for realm, path in paths.items()}
            if current['admin'][KEY] != current['dine'][KEY] or current['admin'][ADDRESS] != ORIGIN:
                raise RuntimeError('Post-write validation failed')
        except Exception:
            for realm in changed:
                replace(paths[realm], original[realm])
            raise
        print('Dine management configured. Root-only rollback directory: ' + str(backup))
        print('Recreate only admin and dine to load configuration; verify HTTPS readiness and signed reads afterwards.')


if __name__ == '__main__':
    main()

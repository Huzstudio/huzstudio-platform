#!/usr/bin/env python3
"""Configure the independent menu-visit signing key on the two existing hosts.

Secrets travel only through captured SSH streams and process memory. No key is
printed, put in argv, or written locally. Existing mismatched keys are rejected.
This command does not deploy, migrate, or restart applications.
"""
import argparse
import base64
import secrets
import shlex
import subprocess

TARGETS = [
    ('huz-backend', '/etc/huzstudio/runtime/dine.env', 'Visits__IngestionKey'),
    ('huz-frontend', '/opt/huzstudio-frontends/dine.env', 'DINE_VISIT_SIGNING_KEY'),
]
REMOTE = r'''
import base64, fcntl, json, os, pathlib, shutil, sys, tempfile, time
path, name, apply = sys.argv[1:]
p = pathlib.Path(path)
lock_name = '/run/lock/huzstudio-frontend-deploy.lock' if name.startswith('DINE_') else '/run/lock/huzstudio-deploy.lock'
lock = open(lock_name, 'a')
fcntl.flock(lock, fcntl.LOCK_EX)
if p.is_symlink() or not p.is_file() or p.stat().st_uid != 0 or p.stat().st_mode & 0o077:
    raise SystemExit('Runtime file must be a root-only regular file')
values = {}
for line in p.read_text().splitlines():
    key, sep, value = line.partition('=')
    if sep:
        if key in values: raise SystemExit('Duplicate environment key')
        values[key] = value
if apply == 'read':
    print(values.get(name, ''))
else:
    key = sys.stdin.read().strip()
    if len(base64.b64decode(key, validate=True)) < 32: raise SystemExit('Invalid visit key')
    if values.get(name) not in (None, '', key): raise SystemExit('Refusing existing key rotation')
    additions = {name: key}
    removals = ['DINE_VISIT_IP_HEADER'] if name == 'DINE_VISIT_SIGNING_KEY' else []
    if any(values.get(k) != v for k,v in additions.items()) or any(k in values for k in removals):
        os.umask(0o077)
        backup = pathlib.Path('/var/lib/huzstudio/visit-config-backups')
        backup.mkdir(mode=0o700, parents=True, exist_ok=True)
        shutil.copy2(p, backup / (p.name + '.' + str(time.time_ns())))
        lines = [line for line in p.read_text().splitlines() if line.partition('=')[0] not in additions and line.partition('=')[0] not in removals]
        text = '\n'.join(lines) + '\n' + ''.join(k+'='+v+'\n' for k,v in additions.items())
        fd, tmp = tempfile.mkstemp(prefix='.visits-', dir=p.parent)
        try:
            with os.fdopen(fd, 'w') as f: f.write(text); f.flush(); os.fsync(f.fileno())
            os.chmod(tmp, 0o600); os.chown(tmp, 0, 0); os.replace(tmp, p)
        finally:
            if os.path.exists(tmp): os.unlink(tmp)
'''


def remote(target, mode, secret=None):
    host, path, name = target
    args = ['sudo', '-n', 'python3', '-c', REMOTE, path, name, mode]
    result = subprocess.run(['ssh', '-o', 'BatchMode=yes', host, shlex.join(args)],
                            input=secret, text=True, capture_output=True, timeout=20)
    if result.returncode:
        raise RuntimeError('Visit configuration failed on ' + host + '; private diagnostics suppressed')
    return result.stdout.strip()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--apply', action='store_true')
    args = parser.parse_args()
    existing = {remote(target, 'read') for target in TARGETS} - {''}
    if len(existing) > 1:
        raise RuntimeError('Existing visit keys differ; refusing implicit rotation')
    key = next(iter(existing), None)
    if key and len(base64.b64decode(key, validate=True)) < 32:
        raise RuntimeError('Existing visit key is invalid')
    if not args.apply:
        print('Visit key present on at least one host.' if key else 'Visit keys not configured.')
        return
    key = key or base64.b64encode(secrets.token_bytes(48)).decode()
    # Nginx must overwrite X-Real-IP, and application ports must stay loopback-only.
    # These are deployment prerequisites, not headers supplied by the browser.
    for target in TARGETS:
        remote(target, 'apply', key)
    if any(remote(target, 'read') != key for target in TARGETS):
        raise RuntimeError('Visit signing key verification failed')
    print('Matching independent visit key configured on both hosts; no secret output. Load through the normal Dine API/web rollout.')


if __name__ == '__main__':
    main()

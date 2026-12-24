#!/usr/bin/env python3
"""Explicitly back up and apply the additive commercial catalog migration with server-owned credentials."""
import argparse
import shlex
import subprocess

REMOTE = r'''
import fcntl, json, pathlib, re, subprocess, sys, tempfile
image = sys.argv[1]
if not re.fullmatch(r'huzstudio/dine:[0-9a-f]{40}', image):
    raise SystemExit('A committed Dine image is required.')
lock = open('/run/lock/huzstudio-deploy.lock', 'a')
fcntl.flock(lock, fcntl.LOCK_EX)
for name in ('/etc/huzstudio/runtime/dine.env', '/etc/huzstudio/migration/dine.env', '/etc/huzstudio/runtime/images.env'):
    path = pathlib.Path(name)
    if path.is_symlink() or not path.is_file() or path.stat().st_uid != 0 or path.stat().st_mode & 0o077:
        raise SystemExit('Expected root-only server configuration.')
result = subprocess.run(['docker', 'image', 'inspect', image], capture_output=True, text=True, timeout=10)
if result.returncode:
    raise SystemExit('Committed Dine image is not loaded yet.')
metadata = json.loads(result.stdout)[0]
if metadata['Config'].get('Labels', {}).get('org.opencontainers.image.revision') != image.split(':')[1]:
    raise SystemExit('Image source revision mismatch.')
backup_dir = pathlib.Path('/var/lib/huzstudio/deploy/catalog-backups')
backup_dir.mkdir(mode=0o700, exist_ok=True)
backup = backup_dir / ('dine-before-catalog-' + image.split(':')[1] + '.dump')
if not backup.exists():
    with backup.open('xb') as output:
        backup.chmod(0o600)
        dumped = subprocess.run(['docker', 'exec', '-u', 'postgres', 'huzstudio-backend-postgres-1',
            'pg_dump', '-U', 'postgres', '-d', 'huz_dine', '--format=custom', '--no-owner', '--no-acl',
            '--lock-wait-timeout=5s'], stdout=output, stderr=subprocess.PIPE, timeout=60)
        if dumped.returncode or backup.stat().st_size < 100:
            backup.unlink()
            raise SystemExit('Private pre-migration backup failed.')
with tempfile.TemporaryDirectory(prefix='dine-catalog-migration-') as folder:
    override = pathlib.Path(folder) / 'compose.yaml'
    override.write_text('services:\n  dine:\n    image: '+image+'\n    env_file:\n      - path: /etc/huzstudio/runtime/dine.env\n        format: raw\n      - path: /etc/huzstudio/migration/dine.env\n        format: raw\n')
    override.chmod(0o600)
    command = ['docker', 'compose', '--project-directory', '/opt/huzstudio/backend',
        '--env-file', '/etc/huzstudio/runtime/images.env', '--profile', 'applications',
        '-f', '/opt/huzstudio/backend/compose.yaml', '-f', str(override),
        'run', '--rm', '--no-deps', 'dine', '--migrate']
    completed = subprocess.run(command, capture_output=True, text=True, timeout=120)
    if completed.returncode:
        raise SystemExit('Dine migration failed; private connection diagnostics suppressed.')
print('Private pre-migration backup retained; Dine catalog migration applied using the owner-only migrator.')
'''


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--image', required=True)
    parser.add_argument('--apply', action='store_true')
    args = parser.parse_args()
    if not args.apply:
        print('Explicit --apply is required. No remote changes made.')
        return
    result = subprocess.run(
        ['ssh', '-o', 'BatchMode=yes', 'huz-backend',
         shlex.join(['sudo', '-n', 'python3', '-c', REMOTE, args.image])],
        capture_output=True, text=True, timeout=150)
    if result.returncode:
        raise SystemExit('Explicit Dine catalog migration failed; private diagnostics suppressed.')
    print(result.stdout.strip())


if __name__ == '__main__':
    main()

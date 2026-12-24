"""Restore a read-only Dine snapshot into a disposable, network-isolated PostgreSQL.

Run with sudo on the backend host. No credentials or row contents are printed.
This is a database restore drill, not an off-host backup or full system recovery.
"""
import os
from pathlib import Path
import re
import subprocess
import tempfile
import time
import uuid


def checked(args, *, stdin=None, stdout=subprocess.PIPE):
    result = subprocess.run(args, stdin=stdin, stdout=stdout,
                            stderr=subprocess.PIPE, timeout=180)
    if result.returncode:
        raise RuntimeError('Restore drill command failed: ' + ' '.join(args) + '; private diagnostics suppressed')
    return result.stdout


def archive_counts(sql):
    counts = {}
    table = None
    for line in sql.decode('utf-8').splitlines():
        if table is not None:
            if line == r'\.':
                table = None
            else:
                counts[table] += 1
        elif line.startswith('COPY '):
            match = re.fullmatch(r'COPY ((?:[a-zA-Z_][a-zA-Z_0-9]*|"[a-zA-Z_][a-zA-Z_0-9]*")\.(?:[a-zA-Z_][a-zA-Z_0-9]*|"[a-zA-Z_][a-zA-Z_0-9]*")) \(.*\) FROM stdin;', line)
            if not match:
                raise RuntimeError('Unexpected archive COPY identifier')
            table = match[1]
            if table in counts:
                raise RuntimeError('Duplicate archive table')
            counts[table] = 0
    if table is not None or not counts or sum(counts.values()) == 0:
        raise RuntimeError('Incomplete or empty snapshot')
    return counts


def main():
    if os.geteuid() != 0:
        raise RuntimeError('Run with sudo on the backend host')
    source = 'huzstudio-backend-postgres-1'
    probe = 'huzstudio-dine-restore-' + uuid.uuid4().hex[:12]
    image = checked(['docker', 'inspect', '--format', '{{.Image}}', source]).decode().strip()
    with tempfile.TemporaryDirectory(prefix='huzstudio-dine-restore-') as folder:
        snapshot = Path(folder) / 'dine.dump'
        with snapshot.open('xb') as output:
            os.chmod(snapshot, 0o600)
            checked(['docker', 'exec', '-u', 'postgres', source, 'pg_dump', '-U', 'postgres', '-d', 'huz_dine',
                     '--format=custom', '--no-owner', '--no-acl', '--lock-wait-timeout=5s'], stdout=output)
        try:
            checked(['docker', 'run', '--detach', '--rm', '--name', probe,
                     '--network=none', '--memory=512m', '--cpus=1', '--pids-limit=128',
                     '--tmpfs', '/var/lib/postgresql:rw,noexec,nosuid,size=384m',
                     '--env', 'POSTGRES_HOST_AUTH_METHOD=trust',
                     '--env', 'POSTGRES_DB=restore_probe', image])
            for _ in range(60):
                ready = subprocess.run(['docker', 'exec', probe, 'pg_isready', '-U', 'postgres', '-d', 'restore_probe'],
                                       capture_output=True, timeout=10)
                if ready.returncode == 0:
                    break
                time.sleep(0.5)
            else:
                raise RuntimeError('Isolated restore PostgreSQL did not become ready')
            with snapshot.open('rb') as source_file:
                checked(['docker', 'exec', '-i', probe, 'pg_restore', '-U', 'postgres',
                         '-d', 'restore_probe', '--exit-on-error', '--no-owner', '--no-acl'], stdin=source_file)
            with snapshot.open('rb') as source_file:
                sql = checked(['docker', 'exec', '-i', probe, 'pg_restore', '--data-only', '--file=-'], stdin=source_file)
            counts = archive_counts(sql)
            for table, expected in counts.items():
                actual = checked(['docker', 'exec', probe, 'psql', '-X', '-U', 'postgres',
                                  '-d', 'restore_probe', '-At', '-v', 'ON_ERROR_STOP=1',
                                  '-c', 'SELECT count(*) FROM ' + table]).decode().strip()
                if int(actual) != expected:
                    raise RuntimeError('Restored table count differs from snapshot')
            print(f'Dine snapshot restored: {len(counts)} tables, {sum(counts.values())} rows; all snapshot row counts match.')
            print('Schema, data and constraints restored with exit-on-error; production database unchanged.')
        finally:
            checked(['docker', 'rm', '--force', '--volumes', probe])
    print('Disposable restore container and temporary snapshot removed. Off-host backup and full recovery remain open.')


if __name__ == '__main__':
    try:
        main()
    except (RuntimeError, OSError, ValueError, subprocess.TimeoutExpired) as error:
        raise SystemExit(str(error)) from None

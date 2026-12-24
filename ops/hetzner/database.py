"""Explicit role provisioning and live isolation/TLS checks, no secret output."""
import argparse
import json
import os
from pathlib import Path
import subprocess

COMPOSE = ['docker', 'compose', '-f', '/opt/huzstudio/backend/compose.yaml']


def sql(statement, db='postgres', role='postgres', password=None, sslmode='verify-full', wrong_name=False):
    command = COMPOSE + ['exec', '-T', '-u', 'postgres']
    env = dict(os.environ)
    if password is not None:
        env.update(PGPASSWORD=password, PGSSLMODE=sslmode, PGSSLROOTCERT='/tls/backend-ca.pem')
        command += ['-e', 'PGPASSWORD', '-e', 'PGSSLMODE', '-e', 'PGSSLROOTCERT']
        if wrong_name:
            env['PGHOSTADDR'] = '127.0.0.1'
            command += ['-e', 'PGHOSTADDR']
    command += ['postgres', 'psql', '-X', '-qAt', '-v', 'ON_ERROR_STOP=1', '-U', role, '-d', db]
    if password is not None:
        command += ['-h', 'wrong.invalid' if wrong_name else 'postgres']
    return subprocess.run(command, input=statement, text=True, capture_output=True, env=env)


def require(result, description, expected=True):
    if (result.returncode == 0) != expected:
        raise RuntimeError(description + ' failed (details suppressed to avoid credential output)')
    return result.stdout.strip()


def provision(state):
    marker = Path('/etc/huzstudio/databases-provisioned')
    if marker.exists():
        raise SystemExit('Already provisioned; use verify instead')
    require(sql('REVOKE CONNECT ON DATABASE postgres FROM PUBLIC; REVOKE CONNECT ON DATABASE template1 FROM PUBLIC;'), 'maintenance DB isolation')
    for item in state['databases'].values():
        db, owner, runtime = item['database'], item['owner'], item['runtime']
        roles = f"CREATE ROLE {owner} LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS PASSWORD '{item['owner_password']}';\nCREATE ROLE {runtime} LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS CONNECTION LIMIT 12 PASSWORD '{item['runtime_password']}';"
        require(sql(roles), 'role creation')
        require(sql(f'CREATE DATABASE {db} OWNER {owner};'), 'database creation')
        grants = f'''REVOKE ALL ON DATABASE {db} FROM PUBLIC;
GRANT CONNECT ON DATABASE {db} TO {runtime};
REVOKE ALL ON SCHEMA public FROM PUBLIC;
ALTER SCHEMA public OWNER TO {owner};
GRANT USAGE ON SCHEMA public TO {runtime};
ALTER DEFAULT PRIVILEGES FOR ROLE {owner} IN SCHEMA public GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO {runtime};
ALTER DEFAULT PRIVILEGES FOR ROLE {owner} IN SCHEMA public GRANT USAGE, SELECT ON SEQUENCES TO {runtime};
'''
        require(sql(grants, db), 'default privilege configuration')
    marker.touch(mode=0o600)
    print('Four empty databases, eight restricted roles and future migration DML grants provisioned.')


def verify(state):
    databases = state['databases']
    for realm, item in databases.items():
        db, owner, runtime = item['database'], item['owner'], item['runtime']
        def runtime_query(statement, **kwargs):
            return sql(statement, kwargs.pop('db', db), runtime, item['runtime_password'], **kwargs)
        actual = require(runtime_query('SELECT ssl FROM pg_stat_ssl WHERE pid=pg_backend_pid();'), realm + ' verified TLS')
        if actual != 't':
            raise RuntimeError('TLS not negotiated')
        require(runtime_query('SELECT 1;', sslmode='disable'), realm + ' cleartext rejection', False)
        require(runtime_query('SELECT 1;', wrong_name=True), realm + ' wrong hostname rejection', False)
        require(runtime_query('CREATE TABLE public.bootstrap_forbidden(id int);'), realm + ' DDL rejection', False)
        require(runtime_query('CREATE ROLE bootstrap_forbidden;'), realm + ' role creation rejection', False)
        for other in databases.values():
            if other['database'] != db:
                require(runtime_query('SELECT 1;', db=other['database']), realm + ' cross DB rejection', False)
        require(sql('CREATE TABLE public.bootstrap_permission_probe(id bigserial PRIMARY KEY, value text);', db, owner, item['owner_password']), realm + ' owner migration probe')
        try:
            require(runtime_query("INSERT INTO public.bootstrap_permission_probe(value) VALUES ('synthetic'); UPDATE public.bootstrap_permission_probe SET value='checked'; SELECT * FROM public.bootstrap_permission_probe; DELETE FROM public.bootstrap_permission_probe;"), realm + ' future table/sequence DML')
        finally:
            require(sql('DROP TABLE public.bootstrap_permission_probe;', db, owner, item['owner_password']), realm + ' probe cleanup')
        print(realm + ': VerifyFull TLS, plaintext/hostname/DDL/role/cross-DB rejection and default DML grants passed.')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('action', choices=['provision', 'verify'])
    args = parser.parse_args()
    if os.geteuid() != 0:
        raise SystemExit('Run with sudo on host')
    state = json.loads(Path('/etc/huzstudio/provision-state.json').read_text())
    (provision if args.action == 'provision' else verify)(state)


if __name__ == '__main__':
    main()

#!/usr/bin/env python3
"""Root-only, insert-only operator import. Payloads and credentials stay outside Git."""
import argparse
import base64
import fcntl
import hashlib
import json
import os
from pathlib import Path
import subprocess
import sys

TABLES = {
    'huz_dine': ('Workspaces', 'Menus', 'Versions', 'Publications', 'Backups', 'Assets', 'Events', 'Domains'),
    'huz_platform': ('Organizations', 'Members', 'Access'),
    'huz_public': ('AspNetUsers', 'Profiles'),
}
CONTAINER = 'huzstudio-backend-postgres-1'


def sql(db, statement):
    result = subprocess.run(
        ['docker', 'exec', '-i', '-u', 'postgres', CONTAINER, 'psql', '-X', '-qAt',
         '-v', 'ON_ERROR_STOP=1', '-d', db], input=statement, text=True, capture_output=True)
    if result.returncode:
        # PostgreSQL diagnostics may contain private row values or password hashes.
        raise RuntimeError(f'{db}: database validation failed; private diagnostics suppressed')
    return result.stdout.strip()


def literal(value):
    return "'" + str(value).replace("'", "''") + "'"


def records(table, rows):
    encoded = base64.b64encode(json.dumps(rows, ensure_ascii=False).encode()).decode()
    return (f'jsonb_populate_recordset(NULL::"{table}", '
            f"convert_from(decode('{encoded}','base64'),'UTF8')::jsonb)")


def save(path, receipt):
    temporary = path.with_suffix('.tmp')
    temporary.write_text(json.dumps(receipt, indent=2))
    temporary.chmod(0o600)
    temporary.replace(path)


def scope(db, table, payload):
    if db == 'huz_public':
        column = 'Id' if table == 'AspNetUsers' else 'UserId'
        return f'"{column}"={literal(payload["source_user_id"])}'
    column = 'Id' if table == 'Organizations' else 'OrganizationId'
    return f'"{column}"={literal(payload["organization_id"])}'


def matches(db, payload):
    for table in TABLES[db]:
        rows = payload['databases'][db][table]
        predicate = scope(db, table, payload)
        statement = (f'WITH expected AS (SELECT to_jsonb(e) AS row FROM {records(table, rows)} e), '
                     f'actual AS (SELECT to_jsonb(t) AS row FROM "{table}" t WHERE {predicate}) '
                     'SELECT NOT EXISTS ((SELECT row FROM expected EXCEPT SELECT row FROM actual) '
                     'UNION ALL (SELECT row FROM actual EXCEPT SELECT row FROM expected));')
        if sql(db, statement) != 't':
            return False
    return True


def preflight(db, payload):
    for table in TABLES[db]:
        if sql(db, f'SELECT count(*) FROM "{table}" WHERE {scope(db, table, payload)};') != '0':
            raise RuntimeError(f'{db}: existing scoped data conflicts; refusing overwrite')
    if db == 'huz_public':
        email = literal(payload['email'].upper())
        if sql(db, f'SELECT count(*) FROM "AspNetUsers" WHERE "NormalizedEmail"={email} OR "NormalizedUserName"={email};') != '0':
            raise RuntimeError('Existing identity email conflicts')
    if db == 'huz_platform':
        if sql(db, 'SELECT count(*) FROM "Products" WHERE "Id"=\'dine\' AND NOT "Disabled";') != '1':
            raise RuntimeError('Dine product access is not enabled')
    if db == 'huz_dine':
        workspace = payload['databases'][db]['Workspaces'][0]
        if sql(db, f'SELECT count(*) FROM "Workspaces" WHERE "Id"={literal(workspace["Id"])} OR "QrId"={literal(workspace["QrId"])};') != '0':
            raise RuntimeError('Restaurant/QR conflicts')


def insert(db, payload, commit):
    statements = ['BEGIN;']
    for table in TABLES[db]:
        statements.append(f'INSERT INTO "{table}" SELECT * FROM {records(table, payload["databases"][db][table])};')
    statements.append('COMMIT;' if commit else 'ROLLBACK;')
    sql(db, '\n'.join(statements))


def media(directory, payload, apply):
    import boto3
    from botocore.exceptions import ClientError
    values = {}
    for line in Path('/etc/huzstudio/runtime/dine.env').read_text().splitlines():
        if '=' in line and not line.lstrip().startswith('#'):
            key, value = line.split('=', 1)
            values[key] = value.strip().strip('\"\'')
    bucket = values['R2__Bucket']
    if bucket != 'huzstudio-dine-next-assets':
        raise RuntimeError('Expected isolated new Dine bucket')
    client = boto3.client('s3', endpoint_url=values['R2__Endpoint'],
                          aws_access_key_id=values['R2__AccessKeyId'],
                          aws_secret_access_key=values['R2__SecretAccessKey'], region_name='auto')
    data = (directory / 'logo.webp').read_bytes()
    if hashlib.sha256(data).hexdigest() != payload['asset_sha256']:
        raise RuntimeError('Asset checksum mismatch')
    if len(payload['asset_map']) != 1:
        raise RuntimeError('This reviewed import supports exactly one normalized logo')
    key = next(iter(payload['asset_map'].values()))
    if not key.startswith('dine/' + payload['organization_id'] + '/logo/') or not key.endswith('.webp'):
        raise RuntimeError('Invalid asset ownership')
    try:
        existing = client.get_object(Bucket=bucket, Key=key)['Body'].read()
    except ClientError as error:
        if error.response['Error']['Code'] not in ('NoSuchKey', '404'):
            raise RuntimeError('Object storage read failed') from None
        if not apply:
            return
        client.put_object(Bucket=bucket, Key=key, Body=data, ContentType='image/webp', IfNoneMatch='*')
        existing = client.get_object(Bucket=bucket, Key=key)['Body'].read()
    if hashlib.sha256(existing).hexdigest() != payload['asset_sha256']:
        raise RuntimeError('Existing/new target object checksum differs; no overwrite')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('directory', type=Path)
    parser.add_argument('--apply', action='store_true')
    parser.add_argument('--password-compatibility-verified', action='store_true')
    args = parser.parse_args()
    if os.geteuid() != 0:
        raise RuntimeError('Run as root on the backend host')
    directory = args.directory.resolve()
    for name in ('payload.json', 'source-snapshot.json', 'logo.webp'):
        file = directory / name
        if file.stat().st_mode & 0o077:
            raise RuntimeError('Private migration files must have mode 0600')
    raw = (directory / 'payload.json').read_bytes()
    payload = json.loads(raw)
    if hashlib.sha256((directory / 'source-snapshot.json').read_bytes()).hexdigest() != payload['source_sha256']:
        raise RuntimeError('Source snapshot checksum mismatch')
    if set(payload['databases']) != set(TABLES):
        raise RuntimeError('Unexpected database scope')
    for db, tables in TABLES.items():
        if set(payload['databases'][db]) != set(tables):
            raise RuntimeError('Unexpected table scope')
    if args.apply and not args.password_compatibility_verified:
        raise RuntimeError('Verify deployed imported-password hasher before applying')
    with open('/run/lock/huzstudio-deploy.lock', 'a') as lock:
        fcntl.flock(lock, fcntl.LOCK_EX)
        receipt_file = directory / 'receipt.json'
        checksum = hashlib.sha256(raw).hexdigest()
        receipt = json.loads(receipt_file.read_text()) if receipt_file.exists() else {'payload_sha256': checksum, 'phases': {}}
        if receipt['payload_sha256'] != checksum:
            raise RuntimeError('Payload changed since first import attempt')
        for db in TABLES:
            state = receipt['phases'].get(db)
            if state:
                if not matches(db, payload):
                    raise RuntimeError(f'{db}: staged/committed data differs; operator review required')
                continue
            preflight(db, payload)
            insert(db, payload, False)
        media(directory, payload, args.apply)
        if args.apply:
            for db in TABLES:  # Identity last: no login before all business data is present.
                if receipt['phases'].get(db):
                    continue
                receipt['phases'][db] = 'committing'
                save(receipt_file, receipt)
                insert(db, payload, True)
                if not matches(db, payload):
                    raise RuntimeError(f'{db}: post-import verification failed')
                receipt['phases'][db] = 'verified'
                save(receipt_file, receipt)
        print('All target transactions and checksums verified' if args.apply else 'Dry run passed; all database transactions rolled back')
        print(json.dumps({db: {table: len(rows) for table, rows in payload['databases'][db].items()} for db in TABLES}))


if __name__ == '__main__':
    try:
        main()
    except Exception as error:
        print(f'Import stopped: {type(error).__name__}: {error}', file=sys.stderr)
        sys.exit(1)

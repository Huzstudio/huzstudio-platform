"""Persistent local-only environment ownership and process helpers."""
import base64
import hashlib
import json
import os
from pathlib import Path
import secrets
import shlex
import subprocess
import time
import urllib.request

ROOT = Path(__file__).resolve().parents[2]
IMAGE = "postgres:18@sha256:edb0c08dc33befd0262ab3b5cf1c4f3f8cfd8b09e88c05b45adee29d6761ddb6"
REALMS = ("public", "platform", "admin")
HTTP = urllib.request.build_opener(urllib.request.ProxyHandler({}))


def private_directory(path):
    path.mkdir(mode=0o700, parents=True, exist_ok=True)
    if path.is_symlink() or not path.is_dir() or path.stat().st_uid != os.getuid() or path.stat().st_mode & 0o077:
        raise RuntimeError("Local state directory must be private, operator-owned and not a symlink")


def save(path, value):
    if path.is_symlink():
        raise RuntimeError("Refusing a symlink state file")
    temporary = path.with_suffix('.pending')
    fd = os.open(temporary, os.O_WRONLY | os.O_CREAT | os.O_TRUNC | os.O_NOFOLLOW, 0o600)
    with os.fdopen(fd, 'w') as output:
        json.dump(value, output)
    os.replace(temporary, path)


def load(path):
    if path.is_symlink() or path.stat().st_mode & 0o077 or path.stat().st_uid != os.getuid():
        raise RuntimeError("Private local state file required")
    return json.loads(path.read_text())


def public_delivery(state):
    selection = state / 'public' / 'delivery.json'
    if selection.is_symlink():
        raise RuntimeError('Refusing a symlink public delivery selection')
    if not selection.exists():
        return {'Delivery__Mode': 'Local'}
    configuration = load(selection)
    if not isinstance(configuration, dict) or set(configuration) != {'mode', 'environmentFile'} or configuration['mode'] != 'Resend' or not isinstance(configuration['environmentFile'], str):
        raise RuntimeError('Explicit public Resend delivery configuration required')
    path = Path(configuration['environmentFile'])
    if not path.is_absolute() or path.is_symlink() or not path.is_file():
        raise RuntimeError('Absolute private Resend environment file required')
    info = path.stat()
    if info.st_uid != os.getuid() or info.st_mode & 0o077 or info.st_size > 16384:
        raise RuntimeError('Resend environment must be private and operator-owned')
    allowed = {'Delivery__Mode', 'RESEND_API_KEY', 'RESEND_FROM_EMAIL', 'RESEND_FROM_NAME'}
    values = {}
    for line in path.read_text().splitlines():
        if not line.strip() or line.lstrip().startswith('#'):
            continue
        key, separator, value = line.partition('=')
        key, value = key.strip(), value.strip()
        if not separator or key not in allowed or key in values:
            raise RuntimeError('Invalid or duplicate Resend environment key')
        if value.startswith(('"', "'")):
            try:
                parts = shlex.split(value)
            except ValueError:
                raise RuntimeError('Invalid quoted Resend setting') from None
            if len(parts) != 1:
                raise RuntimeError('Invalid quoted Resend setting')
            value = parts[0]
        if not value or any(ord(char) < 32 for char in value):
            raise RuntimeError('Invalid Resend setting')
        values[key] = value
    if not values.get('RESEND_API_KEY') or not values.get('RESEND_FROM_EMAIL') or values.get('Delivery__Mode', 'Resend') != 'Resend':
        raise RuntimeError('Complete Resend sender configuration required')
    return {**values, 'Delivery__Mode': 'Resend'}


def public_media(state):
    selection = state / 'public' / 'media.json'
    if selection.is_symlink():
        raise RuntimeError('Refusing a symlink media selection')
    if not selection.exists():
        return {'Media__Mode': 'Disabled'}
    configuration = load(selection)
    if not isinstance(configuration, dict) or set(configuration) != {'mode', 'environmentFile'} or configuration['mode'] != 'R2' or not isinstance(configuration['environmentFile'], str):
        raise RuntimeError('Explicit R2 media configuration required')
    path = Path(configuration['environmentFile'])
    if not path.is_absolute() or path.is_symlink() or not path.is_file():
        raise RuntimeError('Private R2 environment file required')
    info = path.stat()
    if info.st_uid != os.getuid() or info.st_mode & 0o077 or info.st_size > 16384:
        raise RuntimeError('R2 environment must be private and operator-owned')
    allowed = {'Media__Mode', 'R2__AccountId', 'R2__Bucket', 'R2__AccessKeyId', 'R2__SecretAccessKey'}
    values = {}
    for line in path.read_text().splitlines():
        if not line.strip() or line.lstrip().startswith('#'):
            continue
        key, separator, value = line.partition('=')
        key, value = key.strip(), value.strip()
        if not separator or key not in allowed or key in values:
            raise RuntimeError('Invalid or duplicate R2 environment key')
        if value.startswith(('"', "'")):
            try:
                parts = shlex.split(value)
            except ValueError:
                raise RuntimeError('Invalid quoted R2 setting') from None
            if len(parts) != 1:
                raise RuntimeError('Invalid quoted R2 setting')
            value = parts[0]
        if not value or any(ord(char) < 32 for char in value):
            raise RuntimeError('Invalid R2 setting')
        values[key] = value
    if any(not values.get(key) for key in allowed - {'Media__Mode'}) or values.get('Media__Mode', 'R2') != 'R2':
        raise RuntimeError('Complete R2 configuration required')
    return {**values, 'Media__Mode': 'R2'}


def command(args, *, env=None, content=None, cwd=ROOT, timeout=180):
    result = subprocess.run(args, env=env, input=content, cwd=cwd, capture_output=True, text=True, timeout=timeout)
    if result.returncode:
        raise RuntimeError("Local command failed: " + args[0] + "; private diagnostics suppressed")
    return result.stdout.strip()


def identity(pid):
    result = subprocess.run(['ps', '-p', str(pid), '-o', 'stat=,lstart='], capture_output=True, text=True)
    fields = result.stdout.strip().split(None, 1)
    return fields[1] if result.returncode == 0 and len(fields) == 2 and not fields[0].startswith('Z') else ''


def alive(record):
    return bool(record and record.get('identity') and identity(record['pid']) == record['identity'])


def ready(port, path='/health/ready'):
    try:
        with HTTP.open(f'http://127.0.0.1:{port}{path}', timeout=2) as response:
            return response.status == 200
    except OSError:
        return False


def wait_ready(port, path='/health/ready'):
    for _ in range(120):
        if ready(port, path):
            return
        time.sleep(.25)
    raise RuntimeError("Local service readiness timed out; inspect private logs")


def spawn(state, name, args, env, cwd=ROOT):
    log = state / (name + '.log')
    fd = os.open(log, os.O_WRONLY | os.O_CREAT | os.O_APPEND | os.O_NOFOLLOW, 0o600)
    try:
        process = subprocess.Popen(args, env=env, cwd=cwd, stdin=subprocess.DEVNULL, stdout=fd,
                                   stderr=subprocess.STDOUT, start_new_session=True)
    finally:
        os.close(fd)
    record = {'pid': process.pid, 'identity': identity(process.pid)}
    if not record['identity']:
        raise RuntimeError('Local process failed to start')
    return record


def initialize(state, base_port, frontend):
    private_directory(state)
    file = state / 'settings.json'
    if file.exists():
        result = load(file)
        if result['repository'] != str(ROOT):
            raise RuntimeError('State belongs to another checkout')
        return result
    result = {'repository': str(ROOT), 'ports': {realm: base_port + index for index, realm in enumerate(REALMS)},
              'frontend_port': base_port + 3, 'frontend': str(frontend),
              'management_key': base64.b64encode(secrets.token_bytes(32)).decode(),
              'platform_key': base64.b64encode(secrets.token_bytes(32)).decode(), 'realms': {}}
    prefix = 'huzstudio-dev-' + hashlib.sha256(str(state).encode()).hexdigest()[:10]
    for realm in REALMS:
        result['realms'][realm] = {'container': prefix + '-' + realm, 'password': secrets.token_hex(24),
                                   'owner_password': secrets.token_hex(24), 'runtime_password': secrets.token_hex(24)}
        private_directory(state / realm)
    save(file, result)
    return result


def database(state, realm, settings):
    name = settings['container']
    probe = subprocess.run(['docker', 'inspect', name], capture_output=True, text=True)
    volume = name + '-data'
    existing = subprocess.run(['docker', 'volume', 'inspect', volume], capture_output=True, text=True)
    if existing.returncode:
        command(['docker', 'volume', 'create', '--label', 'huzstudio.local.owner=' + str(state), volume])
    elif json.loads(existing.stdout)[0].get('Labels', {}).get('huzstudio.local.owner') != str(state):
        raise RuntimeError('Database volume ownership mismatch')
    if probe.returncode:
        env = state / (realm + '.postgres.env')
        fd = os.open(env, os.O_WRONLY | os.O_CREAT | os.O_TRUNC | os.O_NOFOLLOW, 0o600)
        with os.fdopen(fd, 'w') as output:
            output.write('POSTGRES_PASSWORD=' + settings['password'] + '\nPOSTGRES_DB=identity_' + realm + '\n')
        command(['docker', 'run', '-d', '--name', name, '--label', 'huzstudio.local.owner=' + str(state),
                 '--env-file', str(env), '-p', '127.0.0.1::5432', '--mount', 'type=volume,source=' + name + '-data,target=/var/lib/postgresql',
                 '--memory', '512m', '--cpus', '1', IMAGE])
    else:
        details = json.loads(probe.stdout)[0]
        if details['Config'].get('Labels', {}).get('huzstudio.local.owner') != str(state):
            raise RuntimeError('Database container ownership mismatch')
        command(['docker', 'start', name])
    for _ in range(120):
        result = subprocess.run(['docker', 'exec', name, 'pg_isready', '-h', '127.0.0.1', '-U', 'postgres'], capture_output=True)
        if result.returncode == 0:
            break
        time.sleep(.25)
    else:
        raise RuntimeError('PostgreSQL startup timed out')
    db = 'identity_' + realm
    owner, runtime = db + '_owner', db + '_runtime'
    # Names are fixed, passwords generated hex; never accept operator SQL input.
    sql = f"""SELECT 'CREATE ROLE {owner} LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE PASSWORD ''{settings['owner_password']}''' WHERE NOT EXISTS (SELECT FROM pg_roles WHERE rolname='{owner}')\n\\gexec
SELECT 'CREATE ROLE {runtime} LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE PASSWORD ''{settings['runtime_password']}''' WHERE NOT EXISTS (SELECT FROM pg_roles WHERE rolname='{runtime}')\n\\gexec
ALTER DATABASE {db} OWNER TO {owner};
REVOKE ALL ON DATABASE {db} FROM PUBLIC;
GRANT CONNECT ON DATABASE {db} TO {runtime};
REVOKE ALL ON SCHEMA public FROM PUBLIC;
GRANT USAGE ON SCHEMA public TO {runtime};
ALTER DEFAULT PRIVILEGES FOR ROLE {owner} IN SCHEMA public GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO {runtime};
ALTER DEFAULT PRIVILEGES FOR ROLE {owner} IN SCHEMA public GRANT USAGE ON SEQUENCES TO {runtime};
"""
    command(['docker', 'exec', '-i', name, 'psql', '-U', 'postgres', '-d', db, '-v', 'ON_ERROR_STOP=1'], content=sql)
    details = json.loads(command(['docker', 'inspect', name]))[0]
    port = details['NetworkSettings']['Ports']['5432/tcp'][0]['HostPort']
    return f'Host=127.0.0.1;Port={port};Database={db};SSL Mode=Disable;'


def host(state, settings, realm, connection):
    project = 'Huzstudio.Platform.Api' if realm == 'platform' else 'Huzstudio.Platform.Identity.' + realm.capitalize() + 'Api'
    args = ['dotnet', str(ROOT / 'src' / project / 'bin/Release/net10.0' / (project + '.dll'))]
    # Only standard toolchain settings are inherited. Ambient production secrets/config never leak in.
    env = {key: value for key, value in os.environ.items() if key in ('PATH', 'HOME', 'DOTNET_ROOT', 'TMPDIR', 'LANG')}
    env.update({'DOTNET_ENVIRONMENT': 'Development', 'Urls': f"http://127.0.0.1:{settings['ports'][realm]}",
                'ASPNETCORE_CONTENTROOT': str(ROOT / 'src' / project), 'Turnstile__Enabled': 'false',
                'Management__SigningKey': settings['management_key'], 'ApiProtection__RequestsPerMinute': '1000',
                'Operations__TelemetryEnabled': 'true', 'Operations__OtlpEndpoint': 'http://127.0.0.1:4318'})
    if realm == 'platform':
        env.update({'Organizations__RuntimeConnectionString': connection, 'Organizations__KeyDirectory': str(state / realm / 'keys'), 'Management__PlatformSigningKey': settings['platform_key']})
    else:
        env['Identity__RuntimeConnectionString'] = connection
        if realm == 'public':
            env.update({'PublicAuth__Issuer': env['Urls'] + '/', 'PublicAuth__FrontendOrigin': 'http://127.0.0.1:3000', 'Locations__BaseAddress': f"http://127.0.0.1:{settings['ports']['platform']}/",
                        'Registration__LocalDirectory': str(state / realm / 'identity'), 'Delivery__Mode': 'Local', 'Media__Mode': 'Disabled'})
            env.update(public_delivery(state))
            env.update(public_media(state))
        else:
            env.update({'ApiProtection__AllowedHosts__2': 'host.docker.internal', 'AdminIdentity__Directory': str(state / realm / 'identity'), 'AdminDelivery__Mode': 'Local',
                        'Management__PublicBaseUrl': f"http://127.0.0.1:{settings['ports']['public']}",
                        'Management__PlatformBaseUrl': f"http://127.0.0.1:{settings['ports']['platform']}",
                        'Management__PlatformSigningKey': settings['platform_key'], 'Operations__GrafanaOrigin': 'http://127.0.0.1:3030'})
            for service, target in [('huzstudio-platform-api', 'platform'), ('huzstudio-identity-public', 'public'), ('huzstudio-identity-admin', 'admin')]:
                env['Operations__Services__' + service] = f"http://127.0.0.1:{settings['ports'][target]}"
    return args, env

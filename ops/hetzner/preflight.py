"""Host-only secret-safe env/certificate validation; no API or external service calls."""
import argparse
import base64
import json
import os
from pathlib import Path
import stat
import subprocess
import tempfile

ROOT = Path('/etc/huzstudio')
PRIVATE = Path('/var/lib/huzstudio/private')
REALMS = ('public', 'admin', 'platform', 'dine')


def read_env(path):
    info = path.stat()
    if not path.is_file() or path.is_symlink() or stat.S_IMODE(info.st_mode) != 0o600 or info.st_uid != 0:
        raise RuntimeError('Env ownership/permissions invalid')
    values = {}
    for line in path.read_text().splitlines():
        if not line or line.startswith('#'):
            continue
        key, separator, value = line.partition('=')
        if not separator or key in values or not value or '$' in value or '`' in value:
            raise RuntimeError('Invalid or duplicate env setting')
        values[key] = value
    return values


def checked(args, env=None):
    result = subprocess.run(args, env=env, capture_output=True)
    if result.returncode:
        raise RuntimeError('Certificate or nginx validation failed; output suppressed')
    return result.stdout


def validate_polar(values):
    if not values.get('Polar__AccessToken'):
        return
    for key in ('Polar__Environment', 'Polar__WebhookSecret', 'Polar__MonthlyProductId', 'Polar__AnnualProductId', 'Polar__ProtectionKeyDirectory', 'Polar__ProtectionCertificatePath', 'Polar__ProtectionCertificatePassword'):
        if not values.get(key) or values[key].startswith('<'):
            raise RuntimeError('Configured Polar requires complete protected runtime settings')
    if values['Polar__Environment'] not in ('sandbox', 'production'):
        raise RuntimeError('Polar environment must be sandbox or production')
    if values.get('Polar__LiveCheckoutEnabled') not in ('true', 'false'):
        raise RuntimeError('Polar live checkout requires an explicit boolean setting')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--allow-missing-external', action='store_true', help='Validate infrastructure only; never reports production readiness')
    args = parser.parse_args()
    if os.geteuid() != 0:
        raise SystemExit('Run with sudo on host')
    state = json.loads((ROOT / 'provision-state.json').read_text())
    settings, missing, cert_keys = {}, [], []
    with tempfile.TemporaryDirectory(prefix='huzstudio-preflight-') as work:
        for realm in REALMS:
            values = settings[realm] = read_env(ROOT / 'runtime' / (realm + '.env'))
            migration = read_env(ROOT / 'migration' / (realm + '.env'))
            if any('MigrationConnectionString' in key or key.startswith('AdminBootstrap__') for key in values):
                raise RuntimeError('Privileged credentials in runtime')
            runtime_db = next(value for key, value in values.items() if key.endswith('__RuntimeConnectionString'))
            if 'SSL Mode=VerifyFull;' not in runtime_db or '_runtime;' not in runtime_db:
                raise RuntimeError('Runtime must use VerifyFull and restricted role')
            if any('__RuntimeConnectionString' in key for key in migration):
                raise RuntimeError('Runtime credentials in migration env')
            if values['ApiProtection__RequireHttps'] != 'true' or values['DOTNET_ENVIRONMENT'] != 'Production':
                raise RuntimeError('Production HTTPS required')
            if realm == 'dine':
                validate_polar(values)
            for key, value in values.items():
                if value.startswith('<REQUIRED_'):
                    missing.append(realm + ': ' + key)
            for name, password in state['certificates'][realm].items():
                source = PRIVATE / realm / 'certs' / (name + '.pfx')
                info = source.stat()
                if info.st_uid != 1654 or stat.S_IMODE(info.st_mode) != 0o600:
                    raise RuntimeError('PFX ownership/permissions invalid')
                pem = Path(work) / (realm + '-' + name + '.pem')
                env = dict(os.environ, HUZ_PFX_PASSWORD=password)
                checked(['openssl', 'pkcs12', '-in', str(source), '-passin', 'env:HUZ_PFX_PASSWORD', '-nodes', '-out', str(pem)], env)
                cert_keys.append(checked(['openssl', 'x509', '-in', str(pem), '-pubkey', '-noout']))
                checked(['openssl', 'x509', '-in', str(pem), '-checkend', '2592000', '-noout'])
                command = ['openssl', 'verify', '-CAfile', str(ROOT / 'ca/backend-ca.pem')]
                if name == 'tls':
                    command += ['-verify_hostname', realm + '.backend.huzstudio.com']
                checked(command + [str(pem)])
            print(realm + ': private env and isolated certificates passed.')
        if len(cert_keys) != len(set(cert_keys)):
            raise RuntimeError('Certificate private keys must be independent')
        for left, right, key in [('public', 'admin', 'Management__SigningKey'), ('admin', 'platform', 'Management__PlatformSigningKey'), ('platform', 'dine', 'ProductAccess__DineServiceKey'), ('admin', 'dine', 'Management__DineSigningKey')]:
            if settings[left][key] != settings[right][key]:
                raise RuntimeError('Service key pair mismatch')
        if settings['public']['PublicAuth__DineIntrospectionSecret'] != settings['dine']['Dine__IntrospectionSecret']:
            raise RuntimeError('Dine introspection key mismatch')
        for value in (settings['public']['Management__SigningKey'], settings['admin']['Management__PlatformSigningKey'], settings['admin']['Management__DineSigningKey']):
            if len(base64.b64decode(value, validate=True)) < 32:
                raise RuntimeError('Management key too short')
        keys = [settings['public']['Management__SigningKey'], settings['admin']['Management__PlatformSigningKey'], settings['admin']['Management__DineSigningKey']]
        if len(set(keys)) != len(keys):
            raise RuntimeError('Management keys must differ')
        if settings['admin'].get('Management__DineBaseUrl') != 'https://dine.backend.huzstudio.com:8443/':
            raise RuntimeError('Dine management requires its exact private HTTPS origin')
        # Parse the not-yet-active HTTPS configuration using only temporary local cert files.
        template = Path('/opt/huzstudio/backend/api-https.conf').read_text()
        pem = str(Path(work) / 'public-tls.pem')
        template = template.replace('/etc/letsencrypt/live/api.huzstudio.com/fullchain.pem', pem).replace('/etc/letsencrypt/live/api.huzstudio.com/privkey.pem', pem)
        config = Path(work) / 'nginx.conf'
        config.write_text('events {}\nhttp {\n' + template + '\n}\n')
        checked(['nginx', '-t', '-c', str(config)])
        print('Staged HTTPS nginx syntax and distinct certificate keys passed; no public certificate implied.')
    for entry in missing:
        print('MISSING ' + entry)
    if missing and not args.allow_missing_external:
        raise SystemExit(1)
    print('Infrastructure-only preflight passed; API rollout remains blocked by production credentials and release/migration checks.' if missing else 'Static preflight passed; live API, delivery, backup and rollout checks still required.')


if __name__ == '__main__':
    main()

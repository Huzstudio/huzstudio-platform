"""One-time host-only provisioning. Run with sudo; never prints secret values.

Creates private files only. Refuses to overwrite an existing installation.
Database role creation is a separate explicit operation (database.py provision).
"""
import base64
from ipaddress import ip_address
import json
import os
from pathlib import Path
import secrets
import subprocess
import tempfile

ROOT = Path('/etc/huzstudio')
PRIVATE = Path('/var/lib/huzstudio/private')
REALMS = ('public', 'admin', 'platform', 'dine')


def run(args, env=None):
    result = subprocess.run(args, env=env, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    if result.returncode:
        raise RuntimeError('Certificate operation failed; private files preserved for inspection')


def write(path, content, uid=0, mode=0o600):
    path.parent.mkdir(parents=True, exist_ok=True, mode=0o700)
    with path.open('x') as stream:
        stream.write(content)
    path.chmod(mode)
    os.chown(path, uid, uid)


def leaf(name, directory, password=None, dns=None, uid=0):
    key, crt = directory / (name + '.key'), directory / (name + '.crt')
    with tempfile.TemporaryDirectory(prefix='huzstudio-cert-') as work:
        csr, ext = Path(work) / 'request.csr', Path(work) / 'extensions.cnf'
        run(['openssl', 'req', '-new', '-newkey', 'rsa:3072', '-nodes', '-keyout', str(key), '-out', str(csr), '-subj', '/CN=' + name])
        content = 'basicConstraints=critical,CA:FALSE\nkeyUsage=critical,digitalSignature,keyEncipherment\n'
        if dns:
            content += 'extendedKeyUsage=serverAuth\nsubjectAltName=' + ','.join('DNS:' + item for item in dns) + '\n'
        ext.write_text(content)
        run(['openssl', 'x509', '-req', '-in', str(csr), '-CA', str(ROOT / 'ca/backend-ca.pem'), '-CAkey', str(ROOT / 'ca/backend-ca.key'), '-set_serial', '0x' + secrets.token_hex(16), '-days', '397', '-sha256', '-extfile', str(ext), '-out', str(crt)])
    for path in (key, crt):
        path.chmod(0o600)
        os.chown(path, uid, uid)
    if password:
        env = dict(os.environ, HUZ_PFX_PASSWORD=password)
        pfx = directory / (name + '.pfx')
        run(['openssl', 'pkcs12', '-export', '-inkey', str(key), '-in', str(crt), '-certfile', str(ROOT / 'ca/backend-ca.pem'), '-out', str(pfx), '-passout', 'env:HUZ_PFX_PASSWORD'], env)
        pfx.chmod(0o600)
        os.chown(pfx, uid, uid)
        key.unlink()  # Runtime needs only the encrypted PFX, never a plaintext private key.


def main():
    if os.geteuid() != 0:
        raise SystemExit('Run with sudo on the Hetzner host')
    if (ROOT / 'provision-state.json').exists() or PRIVATE.exists():
        raise SystemExit('Existing installation detected; refusing to overwrite private files')
    try:
        dine_public_address = str(ip_address(os.environ.get("DINE_PUBLIC_API_ADDRESS", "")))
    except ValueError:
        raise SystemExit("Set DINE_PUBLIC_API_ADDRESS to the public ingress IP before provisioning") from None
    os.umask(0o077)
    for directory in ('ca', 'runtime', 'migration', 'postgres', 'nginx'):
        (ROOT / directory).mkdir(parents=True, exist_ok=True, mode=0o700)
    state = {'databases': {}, 'certificates': {}, 'management_public': base64.b64encode(secrets.token_bytes(48)).decode(), 'management_platform': base64.b64encode(secrets.token_bytes(48)).decode(), 'management_dine': base64.b64encode(secrets.token_bytes(48)).decode(), 'dine_introspection': secrets.token_hex(32), 'dine_service': secrets.token_hex(32)}
    run(['openssl', 'req', '-x509', '-newkey', 'rsa:4096', '-nodes', '-sha256', '-days', '3650', '-subj', '/CN=Huzstudio Backend Private CA', '-addext', 'basicConstraints=critical,CA:TRUE,pathlen:0', '-addext', 'keyUsage=critical,keyCertSign,cRLSign', '-keyout', str(ROOT / 'ca/backend-ca.key'), '-out', str(ROOT / 'ca/backend-ca.pem')])
    ca = (ROOT / 'ca/backend-ca.pem').read_text()
    bundle = Path('/etc/ssl/certs/ca-certificates.crt').read_text() + '\n' + ca
    write(ROOT / 'nginx/backend-ca.pem', ca)
    write(ROOT / 'postgres/backend-ca.pem', ca, uid=999)
    leaf('server', ROOT / 'postgres', dns=['postgres'], uid=999)
    os.chown(ROOT / 'postgres', 999, 999)
    write(ROOT / 'postgres-password', secrets.token_hex(32), uid=999)
    for realm in REALMS:
        directory = PRIVATE / realm
        directory.mkdir(parents=True, mode=0o700)
        os.chown(directory, 1654, 1654)
        for child in ('certs', 'trust', 'identity', 'keys'):
            (directory / child).mkdir(mode=0o700)
            os.chown(directory / child, 1654, 1654)
        write(directory / 'trust/backend-ca.pem', ca, uid=1654)
        write(directory / 'trust/ca-bundle.pem', bundle, uid=1654)
        certs = {}
        names = ['tls'] + (['protection'] if realm != 'dine' else ['polar-protection']) + (['signing', 'encryption'] if realm == 'public' else [])
        for name in names:
            certs[name] = secrets.token_hex(32)
            dns = [realm, realm + '.backend.huzstudio.com', 'api.huzstudio.com', 'localhost'] if name == 'tls' else None
            leaf(name, directory / 'certs', password=certs[name], dns=dns, uid=1654)
        state['certificates'][realm] = certs
        database = {'database': 'huz_' + realm, 'owner': 'huz_' + realm + '_owner', 'runtime': 'huz_' + realm + '_runtime', 'owner_password': secrets.token_hex(32), 'runtime_password': secrets.token_hex(32)}
        state['databases'][realm] = database
        def connection(kind):
            return f"Host=postgres;Database={database['database']};Username={database[kind]};Password={database[kind + '_password']};SSL Mode=VerifyFull;Root Certificate=/private/trust/backend-ca.pem;Maximum Pool Size=10;Timeout=3;Command Timeout=5;Include Error Detail=false;Log Parameters=false"
        prefix = 'Organizations' if realm == 'platform' else 'Dine' if realm == 'dine' else 'Identity'
        values = {
            'DOTNET_ENVIRONMENT': 'Production', 'ASPNETCORE_URLS': ('https://+:443;https://+:8443' if realm == 'public' else 'https://+:8443'),
            'ApiProtection__AllowedHosts__0': 'api.huzstudio.com',
            'ApiProtection__AllowedHosts__1': realm + '.backend.huzstudio.com',
            'ApiProtection__AllowedHosts__2': realm,
            'ApiProtection__AllowedHosts__3': 'localhost',
            'ApiProtection__RequireHttps': 'true',
            'ASPNETCORE_Kestrel__Certificates__Default__Path': '/private/certs/tls.pfx',
            'ASPNETCORE_Kestrel__Certificates__Default__Password': certs['tls'],
            'SSL_CERT_FILE': '/private/trust/ca-bundle.pem',
            prefix + '__RuntimeConnectionString': connection('runtime'),
        }
        if realm != 'dine':
            values['Platform__ServiceName'] = {'public': 'huzstudio-identity-public', 'admin': 'huzstudio-identity-admin', 'platform': 'huzstudio-platform-api'}.get(realm, 'huzstudio-' + realm)
            values['Platform__ServiceVersion'] = '0.1.0'
        if realm in ('public', 'admin'):
            keyprefix = 'IdentityKeys' if realm == 'public' else 'AdminIdentity'
            values.update({keyprefix + '__Directory': '/private/identity', keyprefix + '__ProtectionCertificatePath': '/private/certs/protection.pfx', keyprefix + '__ProtectionCertificatePassword': certs['protection'], 'Management__SigningKey': state['management_public'], ('Delivery__Mode' if realm == 'public' else 'AdminDelivery__Mode'): 'Resend', 'RESEND_API_KEY': '<REQUIRED_PRODUCTION_RESEND_KEY>', 'RESEND_FROM_EMAIL': '<REQUIRED_VERIFIED_SENDER>', 'RESEND_FROM_NAME': 'Huzstudio'})
        if realm in ('public', 'admin', 'dine'):
            values.update({'Turnstile__Enabled': 'true', 'Turnstile__SiteKey': '<REQUIRED_PRODUCTION_SITE_KEY>', 'Turnstile__SecretKey': '<REQUIRED_PRODUCTION_SECRET_KEY>', 'Turnstile__AllowedHostnames__0': {'public': 'auth.huzstudio.com', 'admin': 'admin.huzstudio.com', 'dine': 'dine.huzstudio.com'}[realm]})
        if realm == 'public':
            values.update({'PublicAuth__Issuer': 'https://api.huzstudio.com/', 'PublicAuth__DineIntrospectionSecret': state['dine_introspection'], 'Locations__BaseAddress': 'https://platform.backend.huzstudio.com:8443/', 'Media__Mode': 'R2', 'R2__AccountId': '<REQUIRED_R2_ACCOUNT>', 'R2__Bucket': '<REQUIRED_PRIVATE_PROFILE_BUCKET>', 'R2__AccessKeyId': '<REQUIRED_PROFILE_ACCESS_KEY>', 'R2__SecretAccessKey': '<REQUIRED_PROFILE_SECRET_KEY>'})
            for name in ('signing', 'encryption'):
                values['PublicAuth__' + name.title() + 'CertificatePath'] = '/private/certs/' + name + '.pfx'
                values['PublicAuth__' + name.title() + 'CertificatePassword'] = certs[name]
        if realm in ('admin', 'platform'):
            values['Management__PlatformSigningKey'] = state['management_platform']
        if realm in ('admin', 'dine'):
            values['Management__DineSigningKey'] = state['management_dine']
        if realm == 'admin':
            values['Management__DineBaseUrl'] = 'https://dine.backend.huzstudio.com:8443/'
            values.update({'Management__PublicBaseUrl': 'https://public.backend.huzstudio.com:8443/', 'Management__PlatformBaseUrl': 'https://platform.backend.huzstudio.com:8443/'})
        if realm == 'platform':
            values.update({'Organizations__KeyDirectory': '/private/keys', 'Organizations__ProtectionCertificatePath': '/private/certs/protection.pfx', 'Organizations__ProtectionCertificatePassword': certs['protection'], 'ProductAccess__DineServiceKey': state['dine_service']})
        if realm == 'dine':
            values.update({'Dine__Issuer': 'https://api.huzstudio.com/', 'Dine__IntrospectionSecret': state['dine_introspection'], 'Dine__PlatformOrigin': 'https://platform.backend.huzstudio.com:8443/', 'Dine__PublicOrigin': 'https://dine.huzstudio.com', 'ProductAccess__DineServiceKey': state['dine_service'], 'DomainIngress__Mode': 'Manual', 'DomainIngress__PlatformDomain': 'preview-dine.huzstudio.com', 'DomainIngress__PublicAddresses__0': dine_public_address, 'R2__Endpoint': '<REQUIRED_PRODUCT_R2_ENDPOINT>', 'R2__Bucket': '<REQUIRED_PRODUCT_BUCKET>', 'R2__AccessKeyId': '<REQUIRED_PRODUCT_ACCESS_KEY>', 'R2__SecretAccessKey': '<REQUIRED_PRODUCT_SECRET_KEY>', 'Polar__ProtectionKeyDirectory': '/private/keys/polar', 'Polar__ProtectionCertificatePath': '/private/certs/polar-protection.pfx', 'Polar__ProtectionCertificatePassword': certs['polar-protection'], 'Polar__LiveCheckoutEnabled': 'false'})
        write(ROOT / 'runtime' / (realm + '.env'), ''.join(f'{key}={value}\n' for key, value in values.items()))
        write(ROOT / 'migration' / (realm + '.env'), 'DOTNET_ENVIRONMENT=Production\n' + prefix + '__MigrationConnectionString=' + connection('owner') + '\n')
    write(ROOT / 'provision-state.json', json.dumps(state))
    print('Private CA, realm certificates, DB credentials and four env pairs created; external credentials remain explicitly missing.')


if __name__ == '__main__':
    main()

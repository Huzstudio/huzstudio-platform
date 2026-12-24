"""Prepare monitoring private state on the existing backend host; no secret output."""
import os
from pathlib import Path
import secrets
import subprocess
import tempfile

ROOT = Path('/etc/huzstudio/monitoring')
CA = Path('/etc/huzstudio/ca')


def run(args):
    subprocess.run(args, check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)


def certificate(name, uid):
    directory = ROOT / name
    directory.mkdir(mode=0o700, exist_ok=True)
    if (directory / 'server.key').exists():
        return
    dns = 'grafana.monitoring.huzstudio.internal' if name == 'grafana-tls' else 'otlp.monitoring.huzstudio.internal'
    with tempfile.TemporaryDirectory() as work:
        csr = str(Path(work) / 'request.csr')
        extensions = Path(work) / 'extensions.cnf'
        extensions.write_text('basicConstraints=CA:FALSE\nkeyUsage=digitalSignature,keyEncipherment\nextendedKeyUsage=serverAuth\nsubjectAltName=DNS:' + dns + '\n')
        run(['openssl', 'req', '-new', '-newkey', 'rsa:3072', '-nodes', '-keyout', str(directory / 'server.key'), '-out', csr, '-subj', '/CN=' + dns])
        run(['openssl', 'x509', '-req', '-in', csr, '-CA', str(CA / 'backend-ca.pem'), '-CAkey', str(CA / 'backend-ca.key'), '-set_serial', '0x' + secrets.token_hex(16), '-days', '397', '-sha256', '-extfile', str(extensions), '-out', str(directory / 'server.crt')])
    os.chown(directory, uid, uid)
    for file in directory.iterdir():
        os.chown(file, uid, uid)
        file.chmod(0o600)


if os.geteuid() != 0:
    raise SystemExit('Run as root on backend host.')
os.umask(0o077)
ROOT.mkdir(mode=0o700, exist_ok=True)
certificate('grafana-tls', 472)
certificate('collector-tls', 10001)
password = ROOT / 'grafana-admin-password'
if not password.exists():
    password.write_text(secrets.token_urlsafe(48))
    password.chmod(0o600)
    os.chown(password, 472, 472)
print('Monitoring private certificates and bootstrap credential ready.')

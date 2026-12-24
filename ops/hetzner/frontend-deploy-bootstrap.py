#!/usr/bin/env python3
"""Run as root on the existing frontend host; never prints runtime secrets."""
import os
import pwd
import re
import subprocess
import tempfile
from pathlib import Path


def run(*args):
    return subprocess.check_output(args, text=True).strip()


if os.geteuid() != 0:
    raise SystemExit('Run as root.')
base = Path('/opt/huzstudio-frontends')
release = base / 'images.env'
if not release.exists():
    values = []
    for service in ('admin', 'account', 'auth'):
        image = run('docker', 'inspect', '--format', '{{.Config.Image}}',
                    f'huzstudio-frontends-{service}-1')
        if not re.fullmatch('huzstudio/' + service + r':[0-9a-f]{40}', image):
            raise SystemExit('Unexpected running image; inspect before continuing.')
        values.append(f'{service.upper()}_IMAGE={image}\n')
    values.append('DINE_IMAGE=huzstudio/dine:' + '0' * 40 + '\n')
    descriptor = os.open(release, os.O_WRONLY | os.O_CREAT | os.O_EXCL, 0o600)
    with os.fdopen(descriptor, 'w') as stream:
        stream.writelines(values)
else:
    current = release.read_text()
    if not any(line.startswith('DINE_IMAGE=') for line in current.splitlines()):
        descriptor, temporary = tempfile.mkstemp(prefix='.images.', dir=base)
        try:
            with os.fdopen(descriptor, 'w') as stream:
                stream.write(current)
                stream.write('DINE_IMAGE=huzstudio/dine:' + '0' * 40 + '\n')
            os.chmod(temporary, 0o600)
            os.chown(temporary, 0, 0)
            os.replace(temporary, release)
        finally:
            if os.path.exists(temporary):
                os.unlink(temporary)
try:
    user = pwd.getpwnam('huzci')
except KeyError:
    subprocess.run(['useradd', '--create-home', '--shell', '/bin/bash', 'huzci'], check=True)
    user = pwd.getpwnam('huzci')
ssh = Path(user.pw_dir) / '.ssh'
ssh.mkdir(mode=0o700, exist_ok=True)
os.chown(ssh, user.pw_uid, user.pw_gid)
os.chmod(ssh, 0o700)
authorized = ssh / 'authorized_keys'
lines = authorized.read_text().splitlines() if authorized.exists() else []
for service in ('admin', 'account', 'auth', 'dine'):
    key = Path(f'/var/tmp/huzstudio-{service}-deploy.pub').read_text().strip()
    if not re.fullmatch(r'ssh-ed25519 [A-Za-z0-9+/=]+(?: [^\n]+)?', key):
        raise SystemExit('Invalid public key.')
    line = (f'restrict,command="/usr/local/sbin/huzstudio-frontend-deploy-dispatch {service}" '
            + key)
    if line not in lines:
        lines.append(line)
authorized.write_text('\n'.join(lines) + '\n')
os.chown(authorized, user.pw_uid, user.pw_gid)
os.chmod(authorized, 0o600)
sudoers = Path('/etc/sudoers.d/91-huzci-frontend')
sudoers.write_text('huzci ALL=(root) NOPASSWD: /usr/local/sbin/huzstudio-frontend-deploy-image *\n')
os.chmod(sudoers, 0o440)
subprocess.run(['visudo', '-cf', str(sudoers)], check=True)
config = Path('/etc/ssh/sshd_config.d/00-huzstudio-hardening.conf')
original = config.read_text()
updated, count = re.subn(r'(?m)^AllowUsers[ \t]+([^\n]+)$',
                        lambda m: 'AllowUsers ' + m[1] + ('' if 'huzci' in m[1].split() else ' huzci'), original)
if count != 1:
    raise SystemExit('Expected one explicit AllowUsers rule.')
config.write_text(updated)
try:
    subprocess.run(['sshd', '-t'], check=True)
except subprocess.CalledProcessError:
    config.write_text(original)
    raise
subprocess.run(['systemctl', 'reload', 'ssh'], check=True)
print('Frontend deployment identity and current release pins ready.')

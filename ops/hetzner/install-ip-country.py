#!/usr/bin/env python3
"""Install a verified local country table and reload Nginx with rollback."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile


def atomic_write(path, content):
    path.parent.mkdir(parents=True, exist_ok=True)
    temporary = path.with_name(path.name + '.pending')
    temporary.write_bytes(content)
    temporary.chmod(0o644)
    os.replace(temporary, path)


def install(prefixes, manifest, config):
    if os.geteuid() != 0:
        raise PermissionError('Run the installer with sudo')
    content = prefixes.read_bytes()
    metadata = json.loads(manifest.read_text())
    if hashlib.sha256(content).hexdigest() != metadata['sha256']:
        raise ValueError('Country table checksum mismatch')
    frontend = Path('/etc/nginx/conf.d/huzstudio-frontends.conf')
    country = Path('/etc/nginx/conf.d/10-huzstudio-ip-country.conf')
    table = Path('/var/lib/huzstudio/geo/country-prefixes.conf')
    provenance = table.with_name('manifest.json')
    original = frontend.read_text()
    header = 'proxy_set_header CF-IPCountry $huzstudio_app_country;'
    if 'proxy_set_header CF-IPCountry ' in original and header not in original:
        raise ValueError('An unexpected country header rule already exists')
    updated = original if header in original else original.replace(
        'proxy_set_header X-Real-IP $remote_addr;', 'proxy_set_header X-Real-IP $remote_addr;\n        ' + header)
    if header not in updated:
        raise ValueError('No known frontend proxy header location found')
    subprocess.run(['nginx', '-t'], check=True)
    history = Path('/var/lib/huzstudio/frontend-deploy')
    history.mkdir(parents=True, exist_ok=True)
    backup = Path(tempfile.mkdtemp(prefix='ip-country-', dir=history))
    paths = [frontend, country, table, provenance]
    existed = {path: path.exists() for path in paths}
    for index, path in enumerate(paths):
        if existed[path]:
            shutil.copy2(path, backup / str(index))
    try:
        atomic_write(table, content)
        atomic_write(provenance, manifest.read_bytes())
        atomic_write(country, config.read_bytes())
        atomic_write(frontend, updated.encode())
        subprocess.run(['nginx', '-t'], check=True)
        subprocess.run(['systemctl', 'reload', 'nginx'], check=True)
    except BaseException:
        for index, path in enumerate(paths):
            if existed[path]:
                atomic_write(path, (backup / str(index)).read_bytes())
            else:
                path.unlink(missing_ok=True)
        subprocess.run(['nginx', '-t'], check=True)
        subprocess.run(['systemctl', 'reload', 'nginx'], check=True)
        raise
    print('Local country mapping installed for Auth, Account and Dine; Nginx validation and reload passed.')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--prefixes', type=Path, required=True)
    parser.add_argument('--manifest', type=Path, required=True)
    parser.add_argument('--config', type=Path, required=True)
    args = parser.parse_args()
    install(args.prefixes, args.manifest, args.config)

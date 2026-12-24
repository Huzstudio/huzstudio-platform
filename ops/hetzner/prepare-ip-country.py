#!/usr/bin/env python3
"""Compile public IPtoASN country ranges for Nginx; never sends visitor addresses."""
import argparse
import datetime
import gzip
import hashlib
import ipaddress
import json
import os
from pathlib import Path
import re
import urllib.request

SOURCES = {4: 'https://iptoasn.com/data/ip2country-v4.tsv.gz',
           6: 'https://iptoasn.com/data/ip2country-v6.tsv.gz'}
EXCLUDED = ('0.0.0.0/8', '10.0.0.0/8', '100.64.0.0/10', '127.0.0.0/8',
            '169.254.0.0/16', '172.16.0.0/12', '192.0.0.0/24', '192.0.2.0/24',
            '192.168.0.0/16', '198.18.0.0/15', '198.51.100.0/24', '203.0.113.0/24',
            '224.0.0.0/4', '240.0.0.0/4', '::/128', '::1/128', 'fc00::/7',
            'fe80::/10', 'ff00::/8', '2001:db8::/32')

NETWORKS = {version: tuple(ipaddress.ip_network(value) for value in EXCLUDED if ipaddress.ip_network(value).version == version) for version in (4, 6)}

def compile_ranges(content, version):
    previous = -1
    for line in content.decode('ascii').splitlines():
        start, end, country = line.split('\t')
        first, last = ipaddress.ip_address(start), ipaddress.ip_address(end)
        if first.version != version or last.version != version or int(first) > int(last) or int(first) <= previous:
            raise ValueError('Invalid or overlapping country range')
        previous = int(last)
        if country in ('None', 'Unknown', 'ZZ', 'XX', ''):
            continue
        if not re.fullmatch('[A-Z]{2}', country):
            raise ValueError('Invalid country code')
        for prefix in ipaddress.summarize_address_range(first, last):
            # Splitting ranges around exclusions prevents a more-specific data row overriding them.
            pending = [prefix]
            for blocked in NETWORKS[version]:
                remaining = []
                for network in pending:
                    if network.subnet_of(blocked):
                        continue
                    remaining.extend(network.address_exclude(blocked) if blocked.subnet_of(network) else [network])
                pending = remaining
            for network in pending:
                yield f'{network} {country};\n'


def prepare(directory):
    directory.mkdir(parents=True, exist_ok=True)
    temporary = directory / 'country-prefixes.conf.pending'
    manifest = {'source': 'https://iptoasn.com/', 'license': 'PDDL-1.0',
                'preparedAt': datetime.datetime.now(datetime.timezone.utc).isoformat(), 'sources': {}}
    count = 0
    try:
        with temporary.open('w') as output:
            for version, url in SOURCES.items():
                request = urllib.request.Request(url, headers={'User-Agent': 'huzstudio-country-database-updater/1.0'})
                with urllib.request.urlopen(request, timeout=30) as response:
                    compressed = response.read(20_000_001)
                if len(compressed) > 20_000_000:
                    raise ValueError('Country download too large')
                import io
                with gzip.GzipFile(fileobj=io.BytesIO(compressed)) as stream:
                    content = stream.read(100_000_001)
                if len(content) > 100_000_000:
                    raise ValueError('Country data too large')
                rows = 0
                for line in compile_ranges(content, version):
                    output.write(line)
                    rows += 1
                if rows < 100:
                    raise ValueError('Incomplete country table')
                count += rows
                manifest['sources'][str(version)] = {'url': url, 'sha256': hashlib.sha256(compressed).hexdigest(), 'prefixes': rows}
        manifest['sha256'] = hashlib.sha256(temporary.read_bytes()).hexdigest()
        temporary.chmod(0o644)
        os.replace(temporary, directory / 'country-prefixes.conf')
        (directory / 'manifest.json').write_text(json.dumps(manifest, indent=2) + '\n')
        print(f'Prepared {count} country prefixes; visitor data was not accessed.')
    finally:
        temporary.unlink(missing_ok=True)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output', type=Path, required=True)
    prepare(parser.parse_args().output)

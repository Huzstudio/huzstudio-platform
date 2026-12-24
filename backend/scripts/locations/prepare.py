"""Build a reproducible GeoNames catalog. Downloads are explicit and never happen in an API request."""
import argparse
import csv
from datetime import datetime, timezone
import hashlib
import io
import json
from pathlib import Path
import urllib.request
import unicodedata
import zipfile

SOURCE = 'https://download.geonames.org/export/dump/'
LICENSE = 'https://creativecommons.org/licenses/by/4.0/'


def digest(path):
    checksum = hashlib.sha256()
    with path.open('rb') as stream:
        while chunk := stream.read(1024 * 1024): checksum.update(chunk)
    return checksum.hexdigest()


def fetch(directory, name, refresh=False):
    path = directory / name
    if refresh or not path.exists():
        temporary = directory / (name + '.download')
        request = urllib.request.Request(SOURCE + name, headers={'User-Agent': 'HuzstudioLocationImport/1'})
        class NoRedirect(urllib.request.HTTPRedirectHandler):
            def redirect_request(self, *args, **kwargs): return None
        with urllib.request.build_opener(NoRedirect()).open(request, timeout=60) as response, temporary.open('wb') as output:
            size = 0
            while chunk := response.read(1024 * 1024):
                size += len(chunk)
                if size > 2_000_000_000: raise ValueError('source exceeds size budget')
                output.write(chunk)
        temporary.replace(path)
    checksum = digest(path)
    return path, checksum


def clean(value, limit):
    value = ''.join(char for char in value.strip() if unicodedata.category(char) != "Cc")
    if len(value) > limit: raise ValueError('source value exceeds contract')
    return value


def rows(path):
    with zipfile.ZipFile(path) as archive:
        entry = archive.getinfo('allCountries.txt')
        if entry.file_size > 6_000_000_000: raise ValueError('expanded source exceeds size budget')
        with archive.open(entry) as stream:
            for line in io.TextIOWrapper(stream, encoding='utf-8'):
                fields = line.rstrip('\n').split('\t')
                if len(fields) != 19: raise ValueError('unexpected GeoNames row')
                yield fields


def prepare(directory, refresh=False):
    directory.mkdir(parents=True, exist_ok=True)
    country_path, country_hash = fetch(directory, 'countryInfo.txt', refresh)
    data_path, data_hash = fetch(directory, 'allCountries.zip', refresh)
    fetch(directory, 'readme.txt', refresh)
    countries = {}
    obsolete = {'AN', 'CS'}
    for line in country_path.read_text().splitlines():
        if not line or line.startswith('#'): continue
        fields = line.split('\t')
        if len(fields) < 17 or fields[0] in obsolete: continue
        countries[fields[0]] = (int(fields[16]), clean(fields[4], 200), fields[8])
    administrative = {}
    for fields in rows(data_path):
        if fields[8] in countries and fields[6] == 'A' and fields[7] in ('ADM1', 'ADM2', 'ADM3', 'ADM4'):
            level = int(fields[7][-1]); key = tuple([fields[8]] + fields[10:10+level])
            # Multiple features with same source administrative code are not silently assigned.
            if key in administrative and administrative[key] != int(fields[0]):
                raise ValueError('ambiguous source administrative key')
            administrative[key] = int(fields[0])
    output = directory / 'locations.tsv'
    temporary = directory / 'locations.tsv.pending'
    counts = {'country': 0, 'administrative': 0, 'locality': 0, 'incompleteParents': 0}
    seen = set()
    with temporary.open('w', encoding='utf-8', newline='') as stream:
        writer = csv.writer(stream, delimiter='\t', lineterminator='\n', quoting=csv.QUOTE_NONE, quotechar=None, escapechar=None)
        for code, (identifier, name, continent) in sorted(countries.items()):
            writer.writerow([identifier, name, name, code, continent, 'country', 0, '', '', '', '', '', ''])
            seen.add(identifier); counts['country'] += 1
        for fields in rows(data_path):
            identifier = int(fields[0]); code = fields[8]
            if code not in countries or identifier in seen: continue
            administrative_row = fields[6] == 'A' and fields[7] in ('ADM1','ADM2','ADM3','ADM4')
            locality = fields[6] == 'P' and fields[7] not in ('PPLH','PPLQ','PPLW')
            if not administrative_row and not locality: continue
            level = int(fields[7][-1]) if administrative_row else 5
            target = level - 1 if administrative_row else max((i+1 for i,c in enumerate(fields[10:14]) if c and c != '00'), default=0)
            ancestor = countries[code][0]; chain = [ancestor]; found = 0
            for depth in range(1, min(target,4)+1):
                candidate = administrative.get(tuple([code] + fields[10:10+depth]))
                if candidate is not None and candidate != identifier:
                    ancestor = candidate; chain.append(candidate); found = depth
            incomplete = found != target or len(chain) != target + 1
            latitude, longitude = float(fields[4]), float(fields[5])
            if not (-90 <= latitude <= 90 and -180 <= longitude <= 180): raise ValueError('invalid source coordinate')
            kind = 'administrative' if administrative_row else 'locality'
            writer.writerow([identifier, clean(fields[1],200), clean(fields[2],200), code, countries[code][2],kind,level,ancestor,
                             ','.join(map(str,chain)), latitude,longitude,fields[18], '1' if incomplete else '0'])
            seen.add(identifier); counts[kind] += 1; counts['incompleteParents'] += int(incomplete)
    temporary.replace(output)
    manifest = {'format': 1, 'source': 'GeoNames', 'sourceUrl': SOURCE, 'license': LICENSE,
                'attribution': 'Data by GeoNames, CC BY 4.0. Filtered and linked by Huzstudio.',
                'downloadedAt': datetime.fromtimestamp(data_path.stat().st_mtime, timezone.utc).isoformat(),
                'preparedAt': datetime.now(timezone.utc).isoformat(),
                'files': {'countryInfo.txt': country_hash, 'allCountries.zip': data_hash},
                'catalogSha256': digest(output), 'counts': counts,
                'scope': 'countryInfo; ADM1-ADM4; populated places excluding historical/abandoned/destroyed; no ADM5, polygons, postal addresses or full translation coverage'}
    (directory/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+'\n')
    print(json.dumps(counts),flush=True)


if __name__ == '__main__':
    parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--directory',type=Path,required=True);parser.add_argument('--refresh',action='store_true')
    options=parser.parse_args();prepare(options.directory.expanduser().absolute(),options.refresh)

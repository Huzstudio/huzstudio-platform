"""Offline synthetic snapshot proof in a disposable PostgreSQL environment; never downloads GeoNames."""
import hashlib
import json
from pathlib import Path
import subprocess
import sys
import tempfile

from local.environment import ROOT, command, load


def snapshot(folder, name, include_town=True):
    rows=['100\tSynthetic Country\tSynthetic Country\tZZ\tEU\tcountry\t0\t\t\t\t\t\t',
          '101\t'+name+'\t'+name+'\tZZ\tEU\tadministrative\t1\t100\t100\t41\t29\t2026-01-01\t0']
    if include_town:rows.append('102\tSynthetic Town\tSynthetic Town\tZZ\tEU\tlocality\t5\t101\t100,101\t41\t29\t2026-01-01\t0')
    data=('\n'.join(rows)+'\n').encode();(folder/'locations.tsv').write_bytes(data)
    (folder/'manifest.json').write_text(json.dumps({'format':1,'source':'GeoNames','license':'https://creativecommons.org/licenses/by/4.0/',
        'catalogSha256':hashlib.sha256(data).hexdigest(),'counts':{'country':1,'administrative':1,'locality':int(include_town)}}))


def main():
    with tempfile.TemporaryDirectory(prefix='huzstudio-location-proof-') as directory:
        state=Path(directory)/'state';data=Path(directory)/'data';data.mkdir()
        args=['--state',str(state),'--base-port','5801','--without-frontend','--without-telemetry']
        def dev(action,*extra):return command([sys.executable,'scripts/dev.py',action,*args,*extra],timeout=1200)
        try:
            dev('up');settings=load(state/'settings.json');name=settings['realms']['platform']['container']
            def sql(text):return command(['docker','exec','-i',name,'psql','-U','postgres','-d','identity_platform','-At','-v','ON_ERROR_STOP=1'],content=text)
            snapshot(data,'Synthetic Region');dev('import-locations','--snapshot',str(data))
            assert 'already imported' in dev('import-locations','--snapshot',str(data))
            sql('UPDATE "Locations" SET "Disabled"=true WHERE "Id"=101;')
            snapshot(data,'Updated Region',False);dev('import-locations','--snapshot',str(data))
            assert sql('SELECT "Name", "Disabled" FROM "Locations" WHERE "Id"=101;')=='Updated Region|t'
            assert sql('SELECT "SourcePresent" FROM "Locations" WHERE "Id"=102;')=='f'
            digest=sql('SELECT "Sha256" FROM "LocationDatasets" WHERE "Id"=1;')
            (data/'locations.tsv').write_text('corrupt')
            result=subprocess.run([sys.executable,'scripts/dev.py','import-locations',*args,'--snapshot',str(data)],cwd=ROOT,capture_output=True)
            assert result.returncode!=0
            assert digest==sql('SELECT "Sha256" FROM "LocationDatasets" WHERE "Id"=1;')
            assert sql('SELECT count(*) FROM "Locations";')=='3'
            print('Location import proof passed: idempotence, source refresh, preserved admin preference, missing-source tombstone and failed checksum rollback.')
        finally:
            if (state/'settings.json').exists():dev('reset','--confirm','DELETE-LOCAL-DATA')


if __name__=='__main__':main()

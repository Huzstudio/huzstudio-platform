import hashlib
import importlib.util
import json
from pathlib import Path
import tempfile
import unittest
import zipfile

spec = importlib.util.spec_from_file_location('locations_prepare', Path(__file__).resolve().parents[2]/'scripts/locations/prepare.py')
module=importlib.util.module_from_spec(spec);spec.loader.exec_module(module)


def row(identifier,name,kind,feature,admin1='',admin2=''):
    return '\t'.join([str(identifier),name,name,'','41','29',kind,feature,'ZZ','',admin1,admin2,'','','0','','','UTC','2026-01-01'])+'\n'


class LocationPreparationTests(unittest.TestCase):
    def test_hierarchy_fallback_counts_checksum_and_stable_ids(self):
        with tempfile.TemporaryDirectory() as folder:
            directory=Path(folder)
            country=['ZZ','ZZZ','999','','Synthetic Country','','0','0','EU','','','','','','','','100','','']
            (directory/'countryInfo.txt').write_text('\t'.join(country)+'\n')
            (directory/'readme.txt').write_text('Synthetic fixture')
            with zipfile.ZipFile(directory/'allCountries.zip','w') as archive:
                archive.writestr('allCountries.txt',row(101,'Synthetic "Region"','A','ADM1','01')+row(102,'Town','P','PPL','01','missing')+row(103,'Historical','P','PPLH','01'))
            module.prepare(directory)
            rows=[line.split('\t') for line in (directory/'locations.tsv').read_text().splitlines()]
            self.assertEqual(len(rows),3)
            self.assertEqual(rows[2][7],'101');self.assertEqual(rows[2][12],'1')
            manifest=json.loads((directory/'manifest.json').read_text())
            self.assertEqual(manifest['counts']['incompleteParents'],1)
            self.assertEqual(manifest['catalogSha256'],hashlib.sha256((directory/'locations.tsv').read_bytes()).hexdigest())
            self.assertEqual(rows[1][1],'Synthetic "Region"')

    def test_unicode_control_characters_are_removed_without_changing_names(self):
        self.assertEqual(module.clean('Synthetic\u0085 Region',200),'Synthetic Region')

    def test_duplicate_administrative_codes_fail_before_publishing(self):
        with tempfile.TemporaryDirectory() as folder:
            directory=Path(folder)
            (directory/'countryInfo.txt').write_text('ZZ\tZZZ\t999\t\tSynthetic\t\t0\t0\tEU\t\t\t\t\t\t\t\t100\t\t\n')
            (directory/'readme.txt').write_text('Synthetic')
            with zipfile.ZipFile(directory/'allCountries.zip','w') as archive:
                archive.writestr('allCountries.txt',row(101,'One','A','ADM1','01')+row(102,'Two','A','ADM1','01'))
            with self.assertRaises(ValueError):module.prepare(directory)
            self.assertFalse((directory/'locations.tsv').exists())

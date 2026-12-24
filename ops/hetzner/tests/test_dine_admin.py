import base64
import importlib.util
from pathlib import Path
import sys
import unittest

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT))
spec = importlib.util.spec_from_file_location('dine_admin', ROOT / 'configure-dine-admin.py')
module = importlib.util.module_from_spec(spec)
spec.loader.exec_module(module)


class DineAdminConfigurationTests(unittest.TestCase):
    def test_new_independent_pair_and_idempotent_existing_pair(self):
        result = module.configuration({}, {})
        key = result['admin'][module.KEY]
        self.assertGreaterEqual(len(base64.b64decode(key, validate=True)), 32)
        self.assertEqual(key, result['dine'][module.KEY])
        self.assertEqual(module.ORIGIN, result['admin'][module.ADDRESS])
        self.assertEqual(result, module.configuration(result['admin'], result['dine']))

    def test_preserves_partial_pair_and_rejects_conflict_reuse_or_origin_change(self):
        key = base64.b64encode(b'a' * 48).decode()
        other = base64.b64encode(b'b' * 48).decode()
        self.assertEqual(key, module.configuration({module.KEY: key}, {})['dine'][module.KEY])
        for admin, dine in [({module.KEY: key}, {module.KEY: other}),
                            ({module.KEY: key, 'Management__SigningKey': key}, {}),
                            ({module.ADDRESS: 'https://unexpected.invalid/'}, {}),
                            ({module.KEY: base64.b64encode(b'short').decode()}, {})]:
            with self.subTest(admin_keys=list(admin)), self.assertRaises(RuntimeError):
                module.configuration(admin, dine)

    def test_unrelated_configuration_and_comments_are_preserved(self):
        before = '# retained\nOther__Secret=private=value\nManagement__DineBaseUrl=old\n'
        after = module.updated(before, {module.ADDRESS: module.ORIGIN})
        self.assertIn('# retained\nOther__Secret=private=value\n', after)
        self.assertEqual(1, after.count(module.ADDRESS + '='))
        self.assertNotIn('=old', after)
        self.assertEqual(after, module.updated(after, {module.ADDRESS: module.ORIGIN}))


if __name__ == '__main__':
    unittest.main()

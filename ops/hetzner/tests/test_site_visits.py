import base64
import contextlib
import importlib.util
import io
from pathlib import Path
import subprocess
import unittest
from unittest import mock

spec = importlib.util.spec_from_file_location('site_visits_configuration', Path(__file__).resolve().parents[1] / 'configure-site-visits.py')
module = importlib.util.module_from_spec(spec)
spec.loader.exec_module(module)


class SiteVisitConfigurationTests(unittest.TestCase):
    def test_only_exact_application_sites_can_select_runtime_files(self):
        self.assertEqual(module.targets('auth')[0][2], 'SiteVisits__Keys__auth')
        self.assertEqual(module.targets('dine')[1][1], '/opt/huzstudio-frontends/dine.env')
        with self.assertRaises(ValueError):
            module.targets('../admin')

    def test_apply_uses_distinct_site_keys_preserves_existing_keys_and_hides_them(self):
        values = {module.targets('auth')[0]: base64.b64encode(b'a' * 48).decode()}
        def remote(target, mode, secret=None):
            if mode == 'read':
                return values.get(target, '')
            values[target] = secret
        output = io.StringIO()
        with mock.patch.object(module, 'remote', side_effect=remote), mock.patch('sys.argv', ['configure-site-visits.py', '--apply']), contextlib.redirect_stdout(output):
            module.main()
        keys = []
        for site in module.SITES:
            left, right = module.targets(site)
            self.assertEqual(values[left], values[right])
            self.assertGreaterEqual(len(base64.b64decode(values[left], validate=True)), 32)
            self.assertNotIn(values[left], output.getvalue())
            keys.append(values[left])
        self.assertEqual(len(set(keys)), 3)
        self.assertEqual(keys[0], base64.b64encode(b'a' * 48).decode())

    def test_timeout_does_not_expose_command_or_stdin_secret(self):
        with mock.patch.object(module.subprocess, 'run', side_effect=subprocess.TimeoutExpired(['secret-command'], 20, output='private-secret')):
            with self.assertRaises(RuntimeError) as caught:
                module.remote(module.targets('auth')[0], 'apply', 'private-secret')
        self.assertNotIn('private-secret', str(caught.exception))
        self.assertNotIn('secret-command', str(caught.exception))


if __name__ == '__main__':
    unittest.main()

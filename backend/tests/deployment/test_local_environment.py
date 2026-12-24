import importlib.util
import json
import os
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / 'scripts'))
from local import environment


class LocalEnvironmentTests(unittest.TestCase):
    def test_initialization_preserves_keys_and_rejects_another_checkout(self):
        with tempfile.TemporaryDirectory() as folder:
            state = Path(folder) / 'state'
            first = environment.initialize(state, 5501, Path('/synthetic/frontend'))
            second = environment.initialize(state, 5601, Path('/different/frontend'))
            self.assertEqual(first, second)
            self.assertEqual(first['ports']['admin'], 5503)
            self.assertEqual(state.stat().st_mode & 0o777, 0o700)
            self.assertEqual((state / 'settings.json').stat().st_mode & 0o777, 0o600)
            first['repository'] = '/unrelated'
            environment.save(state / 'settings.json', first)
            with self.assertRaises(RuntimeError): environment.initialize(state, 5501, Path('/synthetic'))

    def test_private_state_rejects_symlinks_and_open_permissions(self):
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / 'state'
            environment.private_directory(path)
            file = path / 'settings.json'
            environment.save(file, {'synthetic': True})
            file.chmod(0o644)
            with self.assertRaises(RuntimeError): environment.load(file)
            alias = Path(folder) / 'alias'
            alias.symlink_to(path)
            with self.assertRaises(RuntimeError): environment.private_directory(alias)

    def test_runtime_never_inherits_production_or_migrator_secrets(self):
        with tempfile.TemporaryDirectory() as folder:
            state = Path(folder)
            settings = environment.initialize(state, 5501, Path('/synthetic'))
            with patch.dict(os.environ, {'Identity__MigrationConnectionString': 'synthetic', 'Resend__ApiKey': 'synthetic', 'Turnstile__Enabled': 'true'}):
                for realm in environment.REALMS:
                    _, env = environment.host(state, settings, realm, 'synthetic-runtime')
                    self.assertNotIn('Identity__MigrationConnectionString', env)
                    self.assertNotIn('Resend__ApiKey', env)
                    self.assertEqual(env['Turnstile__Enabled'], 'false')
                    self.assertEqual(env['DOTNET_ENVIRONMENT'], 'Development')
                    if realm == 'public': self.assertEqual(env['Delivery__Mode'], 'Local')

    def test_reused_pid_is_never_treated_as_owned(self):
        record = {'pid': 42, 'identity': 'original-start original-command'}
        with patch.object(environment, 'identity', return_value='new-start unrelated-command'):
            self.assertFalse(environment.alive(record))
        with patch.object(environment, 'identity', return_value=record['identity']):
            self.assertTrue(environment.alive(record))

    def test_explicit_resend_is_persistent_and_public_only(self):
        with tempfile.TemporaryDirectory() as folder:
            state = Path(folder) / 'state'
            settings = environment.initialize(state, 5501, Path('/synthetic'))
            source = Path(folder) / 'resend.env'
            source.write_text('Delivery__Mode=Resend\nRESEND_API_KEY=synthetic-only\nRESEND_FROM_EMAIL=test@example.invalid\nRESEND_FROM_NAME="Huzstudio Test"\n')
            source.chmod(0o600)
            environment.save(state / 'public' / 'delivery.json', {'mode': 'Resend', 'environmentFile': str(source)})
            for _ in range(2):
                _, public = environment.host(state, settings, 'public', 'synthetic-runtime')
                self.assertEqual(public['Delivery__Mode'], 'Resend')
                self.assertEqual(public['RESEND_FROM_NAME'], 'Huzstudio Test')
            for realm in ('admin', 'platform'):
                _, other = environment.host(state, settings, realm, 'synthetic-runtime')
                self.assertNotIn('RESEND_API_KEY', other)
            self.assertNotIn('synthetic-only', (state / 'public' / 'delivery.json').read_text())

    def test_resend_rejects_open_files_duplicate_keys_and_symlinks(self):
        with tempfile.TemporaryDirectory() as folder:
            state = Path(folder) / 'state'
            environment.initialize(state, 5501, Path('/synthetic'))
            source = Path(folder) / 'resend.env'
            source.write_text('RESEND_API_KEY=synthetic\nRESEND_FROM_EMAIL=test@example.invalid\n')
            source.chmod(0o644)
            selection = state / 'public' / 'delivery.json'
            environment.save(selection, {'mode': 'Resend', 'environmentFile': str(source)})
            with self.assertRaises(RuntimeError): environment.public_delivery(state)
            source.chmod(0o600)
            source.write_text('RESEND_API_KEY=first\nRESEND_API_KEY=second\nRESEND_FROM_EMAIL=test@example.invalid\n')
            with self.assertRaises(RuntimeError): environment.public_delivery(state)
            alias = Path(folder) / 'alias.env'
            alias.symlink_to(source)
            environment.save(selection, {'mode': 'Resend', 'environmentFile': str(alias)})
            with self.assertRaises(RuntimeError): environment.public_delivery(state)
            selection.unlink()
            selection.symlink_to(Path(folder) / 'missing.json')
            with self.assertRaises(RuntimeError): environment.public_delivery(state)


class MediaConfigurationTests(unittest.TestCase):
    def test_media_is_explicit_private_and_allowlisted(self):
        with tempfile.TemporaryDirectory() as folder:
            state = Path(folder)
            (state / 'public').mkdir()
            self.assertEqual({'Media__Mode': 'Disabled'}, environment.public_media(state))
            source = state / 'r2.env'
            source.write_text('R2__AccountId=synthetic\nR2__Bucket=synthetic\nR2__AccessKeyId=synthetic\nR2__SecretAccessKey=synthetic\n')
            source.chmod(0o600)
            environment.save(state / 'public' / 'media.json', {'mode': 'R2', 'environmentFile': str(source)})
            self.assertEqual('R2', environment.public_media(state)['Media__Mode'])
            source.chmod(0o644)
            with self.assertRaises(RuntimeError): environment.public_media(state)
            source.chmod(0o600)
            source.write_text(source.read_text() + 'UNKNOWN=value\n')
            with self.assertRaises(RuntimeError): environment.public_media(state)

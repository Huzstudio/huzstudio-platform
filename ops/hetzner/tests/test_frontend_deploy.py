"""Exercise rollout failure paths with fake Docker; never touches live containers."""
import os
from pathlib import Path
import subprocess
import tempfile
import unittest

SOURCE = Path(__file__).resolve().parents[1]
REVISION = 'a' * 40
PREVIOUS = 'b' * 40


class DeploymentTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.base = self.root / 'frontends'
        self.base.mkdir()
        self.release = self.base / 'images.env'
        self.original = ''.join(f'{s.upper()}_IMAGE=huzstudio/{s}:{PREVIOUS}\n'
                                for s in ('admin', 'account', 'auth', 'dine'))
        self.release.write_text(self.original)
        self.release.chmod(0o600)
        script = (SOURCE / 'frontend-deploy-image.sh').read_text()
        script = script.replace('/opt/huzstudio-frontends', str(self.base))
        script = script.replace('/var/lib/huzstudio/frontend-deploy', str(self.root / 'history'))
        script = script.replace('/run/lock/huzstudio-frontend-deploy.lock', str(self.root / 'lock'))
        # The harness can run as non-root; ownership is checked against its uid.
        script = script.replace("== '0:600'", f"== '{os.getuid()}:600'")
        self.script = self.root / 'deploy.sh'
        self.script.write_text(script)
        binary = self.root / 'bin'
        binary.mkdir()
        docker = binary / 'docker'
        docker.write_text('''#!/usr/bin/env python3
import os, sys
from pathlib import Path
root = Path(os.environ['TEST_ROOT'])
args = sys.argv[1:]
with (root / 'calls').open('a') as log:
    log.write(' '.join(args) + '\\n')
if args[:2] == ['image', 'inspect']:
    if 'revision' in args[3]:
        print(os.environ.get('TEST_REVISION', 'a' * 40))
    else:
        print(os.environ.get('TEST_SOURCE', 'https://github.com/berkayhuz/huzstudio-account'))
if args[0] == 'compose' and 'up' in args and os.environ.get('TEST_FAIL'):
    marker = root / 'failed'
    if not marker.exists():
        marker.touch()
        sys.exit(1)
''')
        docker.chmod(0o755)
        flock = binary / 'flock'
        flock.write_text('#!/bin/sh\nexit 0\n')
        flock.chmod(0o755)
        stat = binary / 'stat'
        stat.write_text('''#!/usr/bin/env python3
import os, sys
info = os.stat(sys.argv[3])
print(f"{info.st_uid}:{info.st_mode & 0o777:o}")
''')
        stat.chmod(0o755)
        self.env = dict(os.environ, PATH=str(binary) + ':' + os.environ['PATH'],
                        TEST_ROOT=str(self.root))

    def deploy(self, payload=b'image', service='account', revision=REVISION):
        return subprocess.run(['bash', str(self.script), service, revision], input=payload,
                              env=self.env, capture_output=True)

    def test_success_updates_only_requested_app(self):
        result = self.deploy()
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertIn(f'ACCOUNT_IMAGE=huzstudio/account:{REVISION}', self.release.read_text())
        self.assertIn(f'ADMIN_IMAGE=huzstudio/admin:{PREVIOUS}', self.release.read_text())
        self.assertFalse(list((self.root / 'history').iterdir()))

    def test_failed_readiness_restores_previous_release(self):
        self.env['TEST_FAIL'] = '1'
        result = self.deploy()
        self.assertNotEqual(result.returncode, 0)
        self.assertEqual(self.release.read_text(), self.original)
        self.assertIn(b'previous release restored and healthy', result.stderr)
        calls = (self.root / 'calls').read_text()
        self.assertEqual(calls.count('up -d --no-deps --wait'), 2)

    def test_wrong_revision_or_source_never_rolls_out(self):
        for name, value in [('TEST_REVISION', PREVIOUS), ('TEST_SOURCE', 'wrong-repository')]:
            with self.subTest(name=name):
                self.env[name] = value
                self.assertNotEqual(self.deploy().returncode, 0)
                self.assertEqual(self.release.read_text(), self.original)
                self.assertNotIn('compose', (self.root / 'calls').read_text())
                del self.env[name]

    def test_dine_deployment_updates_only_the_new_application(self):
        self.env['TEST_SOURCE'] = 'https://github.com/berkayhuz/huzstudio-dine-web'
        result = self.deploy(service='dine')
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertIn(f'DINE_IMAGE=huzstudio/dine:{REVISION}', self.release.read_text())
        self.assertIn(f'ADMIN_IMAGE=huzstudio/admin:{PREVIOUS}', self.release.read_text())

    def test_empty_input_and_invalid_arguments_are_rejected(self):
        self.assertNotEqual(self.deploy(payload=b'').returncode, 0)
        self.assertEqual(self.deploy(service='invalid').returncode, 64)
        self.assertEqual(self.deploy(revision='main;id').returncode, 64)
        self.assertEqual(self.release.read_text(), self.original)

    def test_dispatch_rejects_shell_and_cross_application_commands(self):
        for command in ('id', 'deploy-image auth ' + REVISION,
                        'deploy-image account ' + REVISION + ' extra',
                        'deploy-image account main;id'):
            result = subprocess.run(['bash', str(SOURCE / 'frontend-deploy-dispatch.sh'), 'account'],
                                    env=dict(os.environ, SSH_ORIGINAL_COMMAND=command),
                                    capture_output=True)
            self.assertEqual(result.returncode, 64, command)


if __name__ == '__main__':
    unittest.main()

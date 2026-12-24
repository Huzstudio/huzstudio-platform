"""Contract checks for the read-only source inventory, using an isolated fixture repo."""

import importlib.util
import json
from pathlib import Path
import subprocess
import tempfile
import unittest

SCRIPT = Path(__file__).with_name("capture-legacy.py")
SPEC = importlib.util.spec_from_file_location("capture_legacy", SCRIPT)
INVENTORY = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(INVENTORY)


class CaptureLegacyTests(unittest.TestCase):
    def setUp(self):
        self.directory = tempfile.TemporaryDirectory()
        self.root = Path(self.directory.name)
        for folder in INVENTORY.SOURCE_FOLDERS:
            (self.root / folder).mkdir()
        page = self.root / "app/dine/(marketing)/contact/page.tsx"
        page.parent.mkdir(parents=True)
        page.write_text("export default function Page() { return null; }\n")
        (self.root / "lib/data.ts").write_text("client.from('menus'); client.from('menus');\n")
        (self.root / ".env.local").write_text("PRIVATE_SENTINEL=must-not-be-in-inventory\n")
        for args in (["init", "-q"], ["add", "app", "lib"],
                     ["-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "-qm", "fixture"]):
            subprocess.run(["git", "-C", str(self.root), *args], check=True, capture_output=True)

    def tearDown(self):
        self.directory.cleanup()

    def command(self, *arguments):
        return subprocess.run(["python3", str(SCRIPT), "--source", str(self.root), *map(str, arguments)], capture_output=True, text=True)

    def test_source_groups_hashes_and_dependencies_without_secrets(self):
        result = INVENTORY.capture(self.root, "2026-10-24")
        self.assertEqual("/dine/contact", result["routes"][0]["internalPath"])
        self.assertEqual(["lib/data.ts"], result["dataAccess"]["from:menus"])
        self.assertEqual(2, len(result["files"]))
        self.assertTrue(all(len(row["sha256"]) == 64 for row in result["files"]))
        self.assertNotIn("PRIVATE_SENTINEL", json.dumps(result))

    def test_changed_source_fails_check_without_rewriting_baseline(self):
        output = tempfile.TemporaryDirectory()
        self.addCleanup(output.cleanup)
        baseline = Path(output.name) / "baseline.json"
        self.assertEqual(0, self.command("--date", "2026-10-24", "--output", baseline).returncode)
        original = baseline.read_bytes()
        self.assertEqual(0, self.command("--check", baseline).returncode)
        (self.root / "lib/data.ts").write_text("client.rpc('save_menu');\n")
        self.assertEqual(1, self.command("--check", baseline).returncode)
        self.assertEqual(original, baseline.read_bytes())
        self.assertEqual(1, self.command("--output", baseline).returncode)
        self.assertEqual(original, baseline.read_bytes())

    def test_symlinks_are_rejected(self):
        (self.root / "lib/external.ts").symlink_to(self.root / ".env.local")
        self.assertEqual(1, self.command().returncode)


if __name__ == "__main__":
    unittest.main()

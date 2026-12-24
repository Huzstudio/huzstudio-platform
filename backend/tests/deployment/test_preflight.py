import base64
import importlib.util
import os
from pathlib import Path
import tempfile
import unittest

spec = importlib.util.spec_from_file_location("preflight", Path(__file__).resolve().parents[2] / "scripts/verify-deployment.py")
module = importlib.util.module_from_spec(spec)
spec.loader.exec_module(module)


class PreflightTests(unittest.TestCase):
    def test_private_files_reject_world_readable_symlinks_duplicates_and_interpolation(self):
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / "settings"
            path.write_text("Secret=synthetic\n")
            path.chmod(0o600)
            self.assertEqual(module.read_private(path), {"Secret": "synthetic"})
            path.chmod(0o644)
            with self.assertRaises(ValueError): module.read_private(path)
            path.chmod(0o600)
            link = Path(directory) / "link"
            link.symlink_to(path)
            with self.assertRaises(ValueError): module.read_private(link)
            for content in ("A=x\nA=y", "A=${OTHER}", "not-an-assignment", "A='quoted'"):
                path.write_text(content)
                with self.assertRaises(ValueError): module.read_private(path)

    def test_runtime_rejects_insecure_database_and_migrator_credentials(self):
        errors = module.validate("platform", {"Organizations__RuntimeConnectionString": "Host=db;Username=postgres;SSL Mode=Disable", "Identity__MigrationConnectionString": "synthetic"})
        self.assertIn("database TLS must use VerifyFull", errors)
        self.assertIn("runtime requires a restricted database role", errors)
        self.assertIn("runtime must not contain migration/bootstrap credentials", errors)
        self.assertFalse(any("synthetic" in error for error in errors))

    def test_invalid_origins_and_private_path_escapes_are_rejected(self):
        for origin in ("http://api.example.com", "https://user:pass@api.example.com", "https://api.example.com/other", "https://api.example.com?x=1"):
            self.assertFalse(module.https_origin(origin))
        self.assertTrue(module.https_origin("https://api.example.com/"))
        errors = module.validate("public", {"IdentityKeys__Directory": "/private/../keys", "Turnstile__Enabled": "false"})
        self.assertIn("private path required for IdentityKeys__Directory", errors)
        self.assertIn("Turnstile must be enabled", errors)
        missing_locations = module.validate("public", {})
        self.assertIn("missing Locations__BaseAddress", missing_locations)
        insecure_locations = module.validate("public", {"Locations__BaseAddress": "http://127.0.0.1:5302/"})
        self.assertIn("location catalog endpoint must be an HTTPS origin", insecure_locations)

    def test_complete_platform_settings_pass(self):
        values = {"ApiProtection__AllowedHosts__0": "api.example.com", "ASPNETCORE_Kestrel__Certificates__Default__Path": "/private/tls/server.pfx", "ASPNETCORE_Kestrel__Certificates__Default__Password": "synthetic", "Organizations__RuntimeConnectionString": "Host=db;Username=platform_runtime;SSL Mode=VerifyFull", "Organizations__KeyDirectory": "/private/keys", "Organizations__ProtectionCertificatePath": "/private/keys/protection.pfx", "Organizations__ProtectionCertificatePassword": "synthetic", "Management__PlatformSigningKey": base64.b64encode(b"synthetic-test-key-only-32-bytes").decode()}
        self.assertEqual(module.validate("platform", values), [])


if __name__ == "__main__":
    unittest.main()

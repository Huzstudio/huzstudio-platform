import importlib.util
from pathlib import Path
import unittest

spec = importlib.util.spec_from_file_location('preflight', Path(__file__).resolve().parents[1] / 'preflight.py')
preflight = importlib.util.module_from_spec(spec)
spec.loader.exec_module(preflight)


class PolarPreflightTests(unittest.TestCase):
    def settings(self):
        return dict(Polar__AccessToken='synthetic-token', Polar__Environment='production',
                    Polar__WebhookSecret='synthetic-secret', Polar__MonthlyProductId='monthly',
                    Polar__AnnualProductId='annual', Polar__ProtectionKeyDirectory='/private/keys',
                    Polar__ProtectionCertificatePath='/private/cert.pfx',
                    Polar__ProtectionCertificatePassword='synthetic-password',
                    Polar__LiveCheckoutEnabled='false')

    def test_production_and_sandbox_with_explicit_sales_gate(self):
        for environment in ('production', 'sandbox'):
            for enabled in ('false', 'true'):
                with self.subTest(environment=environment, enabled=enabled):
                    preflight.validate_polar(self.settings() | {'Polar__Environment': environment, 'Polar__LiveCheckoutEnabled': enabled})

    def test_rejects_incomplete_credentials_and_protection(self):
        for key in self.settings().keys() - {'Polar__AccessToken', 'Polar__LiveCheckoutEnabled'}:
            for value in ('', '<REQUIRED_VALUE>'):
                with self.subTest(key=key, value=value), self.assertRaises(RuntimeError):
                    preflight.validate_polar(self.settings() | {key: value})

    def test_rejects_unknown_environment_or_implicit_sales_gate(self):
        for setting in ({'Polar__Environment': 'live'}, {'Polar__LiveCheckoutEnabled': ''}, {'Polar__LiveCheckoutEnabled': 'TRUE'}):
            with self.subTest(setting=setting), self.assertRaises(RuntimeError):
                preflight.validate_polar(self.settings() | setting)


if __name__ == '__main__':
    unittest.main()

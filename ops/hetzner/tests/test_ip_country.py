import importlib.util
import ipaddress
from pathlib import Path
import unittest

SPEC = importlib.util.spec_from_file_location('ip_country', Path(__file__).parents[1] / 'prepare-ip-country.py')
COUNTRY = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(COUNTRY)


class CountryCompilerTests(unittest.TestCase):
    def test_ipv4_and_ipv6_country_ranges_compile_to_cidrs(self):
        self.assertEqual(['8.8.8.0/24 US;\n'], list(COUNTRY.compile_ranges(b'8.8.8.0\t8.8.8.255\tUS\n', 4)))
        self.assertEqual(['2606:4700:4700::/112 US;\n'], list(COUNTRY.compile_ranges(b'2606:4700:4700::\t2606:4700:4700::ffff\tUS\n', 6)))

    def test_unknown_and_private_addresses_have_no_country_hint(self):
        self.assertEqual([], list(COUNTRY.compile_ranges(b'1.0.0.0\t1.0.0.255\tUnknown\n10.0.0.0\t10.255.255.255\tTR\n', 4)))
        self.assertEqual([], list(COUNTRY.compile_ranges(b'2001:db8::\t2001:db8::ffff\tTR\n', 6)))
        rows = list(COUNTRY.compile_ranges(b'0.0.0.0\t255.255.255.255\tUS\n', 4))
        networks = [ipaddress.ip_network(row.split()[0]) for row in rows]
        self.assertTrue(any(ipaddress.ip_address('8.8.8.8') in network for network in networks))
        for value in ['10.1.2.3', '127.0.0.1', '192.168.1.1', '198.51.100.1', '203.0.113.1']:
            self.assertFalse(any(ipaddress.ip_address(value) in network for network in networks), value)

    def test_malformed_overlap_and_configuration_injection_fail(self):
        for data in [b'8.8.8.0\t8.8.8.255\tUS;bad\n', b'8.8.8.255\t8.8.8.0\tUS\n',
                     b'8.8.8.0\t8.8.8.255\tUS\n8.8.8.128\t8.8.8.255\tTR\n']:
            with self.assertRaises(ValueError):
                list(COUNTRY.compile_ranges(data, 4))

    def test_ingress_overwrites_hint_only_for_first_party_hosts(self):
        source = (Path(__file__).parents[1] / 'ip-country.conf').read_text()
        self.assertIn('geo $remote_addr $huzstudio_ip_country', source)
        for host in ['auth', 'account', 'dine']:
            self.assertIn(host + '.huzstudio.com $huzstudio_ip_country;', source)
        self.assertIn('default "";', source)
        self.assertNotIn('forwarded', source.lower())


if __name__ == '__main__':
    unittest.main()

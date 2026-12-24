import importlib.util
from pathlib import Path
import unittest


spec = importlib.util.spec_from_file_location('dine_restore', Path(__file__).parents[1] / 'verify-dine-restore.py')
module = importlib.util.module_from_spec(spec)
spec.loader.exec_module(module)


class ArchiveCountTests(unittest.TestCase):
    def test_copy_counts_rows_including_escaped_newlines_and_empty_tables(self):
        sql = b'COPY public.menu (id, value) FROM stdin;\n1\tcoffee\\nline\n2\t\\N\n\\.\nCOPY public."__EFMigrationsHistory" (id) FROM stdin;\n\\.\n'
        self.assertEqual({'public.menu': 2, 'public."__EFMigrationsHistory"': 0}, module.archive_counts(sql))

    def test_truncated_copy_and_empty_snapshot_fail(self):
        for sql in (b'', b'COPY public.menu (id) FROM stdin;\n1\n',
                    b'COPY public.menu (id) FROM stdin;\n\\.\n'):
            with self.subTest(sql=sql), self.assertRaises(RuntimeError):
                module.archive_counts(sql)

    def test_unsafe_table_identifier_fails_before_becoming_sql(self):
        with self.assertRaises(RuntimeError):
            module.archive_counts(b'COPY public.menu;DROP TABLE x (id) FROM stdin;\n1\n\\.\n')

    def test_duplicate_table_fails_instead_of_overwriting_count(self):
        with self.assertRaises(RuntimeError):
            module.archive_counts(b'COPY public.menu (id) FROM stdin;\n1\n\\.\nCOPY public.menu (id) FROM stdin;\n2\n\\.\n')

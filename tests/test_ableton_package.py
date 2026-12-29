import pathlib
import unittest


class PackageLoadingTests(unittest.TestCase):
    def test_live_import_statement_accepts_package_name(self):
        scripts = pathlib.Path(__file__).parents[1] / "integrations" / "ableton"
        packages = [p for p in scripts.iterdir() if (p / "__init__.py").is_file()]
        self.assertEqual([p.name for p in packages], ["Deluxe_Mikro_Manager"])
        for package in packages:
            # Live loads the selected script using a Python import statement.
            self.assertTrue(package.name.isidentifier())
            compile("import " + package.name, "<Live script loader>", "exec")

"""Failures that would otherwise surface only in another platform/language."""
import csv
import importlib.util
from pathlib import Path
import subprocess
import sys
import unittest

ROOT = Path(__file__).resolve().parents[1]
spec = importlib.util.spec_from_file_location("localize", ROOT / "scripts/localize.py")
catalog = importlib.util.module_from_spec(spec)
spec.loader.exec_module(catalog)


class CatalogTests(unittest.TestCase):
    def row(self, **changes):
        value = dict(key="test.title", platform="common", language="en", text="Open {name}",
                     state="draft", comment="Complete action message", locked="")
        value.update(changes)
        return value

    def test_invalid_source_rows(self):
        for change in (dict(platform="desktop"), dict(key="Open title"), dict(comment=""),
                       dict(text="Open {name"), dict(language="../en"), dict(language="pt-br")):
            with self.subTest(change=change), self.assertRaises(ValueError):
                catalog.validate([self.row(**change)])
        with self.assertRaises(ValueError):
            catalog.validate([self.row(), self.row()])

    def test_translations_and_overrides_keep_complete_arguments(self):
        source = self.row(locked="Open")
        for row in (self.row(language="de", text="Open"),
                    self.row(language="de", text="Display {name}"),
                    self.row(platform="android", text="Open {path}")):
            with self.subTest(row=row), self.assertRaises(ValueError):
                catalog.validate([source, row])
        with self.assertRaises(ValueError):
            catalog.validate([self.row(language="de")])

    def test_native_export_respects_platform_and_release_gate(self):
        with catalog.SOURCE.open(encoding="utf-8-sig", newline="") as stream:
            rows = catalog.validate(list(csv.DictReader(stream)))
        rows.append(self.row(language="sv", state="approved"))
        android = catalog.export_data(rows, "android")
        windows = catalog.export_data(rows, "windows")
        self.assertEqual(13, len(android["releasedLanguages"]))
        self.assertNotIn("sv", android["strings"])
        self.assertIn("fr", android["strings"])
        self.assertEqual({}, android["guides"])
        self.assertEqual({}, windows["guides"])
        self.assertIn("ui.help", android["strings"]["en"])
        self.assertNotIn("windows.live_preferences_found", android["strings"]["en"])
        self.assertIn("USB host", android["help"]["en"]["setup"]["text"])
        self.assertIn("sound", android["help"]["en"])
        self.assertIn("patterns", windows["help"]["en"])
        self.assertIn("instrument app supplies the sound", android["help"]["en"]["sound"]["text"])
        self.assertNotIn("komplete", android["help"]["en"])
        self.assertNotIn("komplete", windows["help"]["en"])
        self.assertNotEqual(android["help"]["en"]["setup"], windows["help"]["en"]["setup"])
        self.assertNotIn("setup", catalog.export_data(rows, "macos")["help"]["en"])

    def test_checked_in_generated_catalog_is_current(self):
        result = subprocess.run([sys.executable, str(ROOT / "scripts/localize.py"), "--check"],
                                cwd=ROOT, capture_output=True, text=True)
        self.assertEqual(0, result.returncode, result.stdout + result.stderr)

    def test_release_gate_rejects_incomplete_translation(self):
        with catalog.SOURCE.open(encoding="utf-8-sig", newline="") as stream:
            rows = catalog.validate(list(csv.DictReader(stream)))
        rows = [row for row in rows if not (row["key"] == "ui.help" and row["language"] == "fr")]
        with self.assertRaisesRegex(ValueError, "Released translation missing"):
            catalog.csharp(rows)

    def test_all_released_topics_are_translated_and_keep_hardware_labels(self):
        with catalog.SOURCE.open(encoding="utf-8-sig", newline="") as stream:
            rows = catalog.validate(list(csv.DictReader(stream)))
        for platform in catalog.PLATFORMS:
            data = catalog.export_data(rows, platform)
            for language in data["releasedLanguages"]:
                with self.subTest(platform=platform, language=language):
                    self.assertEqual("Language", data["strings"][language]["ui.language"])
                    self.assertIn("MIDI 60", data["help"][language]["playing"]["text"])
                    self.assertIn("Pad Mode", data["help"][language]["playing"]["text"])
                    if language != "en":
                        self.assertNotEqual(data["help"]["en"]["playing"]["text"], data["help"][language]["playing"]["text"])
                    self.assertNotIn("\u2581", data["help"][language]["playing"]["text"])


if __name__ == "__main__":
    unittest.main()

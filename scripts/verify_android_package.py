"""Inspect the built Android app's identity, icons, notices and permissions."""
import argparse
import json
import os
import re
import subprocess
from pathlib import Path
import zipfile


def verify(apk, sdk):
    tools = sorted((sdk / "build-tools").iterdir(), key=lambda p: tuple(int(n) for n in re.findall(r"\d+", p.name)))
    aapt = tools[-1] / ("aapt2.exe" if os.name == "nt" else "aapt2")
    badging = subprocess.check_output([str(aapt), "dump", "badging", str(apk)], text=True, encoding="utf-8")
    assert "name='com.acceleratordeluxe.mikromanager'" in badging
    assert "application-label:'Deluxe Mikro Manager'" in badging
    assert "ic_launcher.xml" in badging, "Missing branded launcher icon"
    permissions = re.findall(r"uses-permission: name='([^']+)'", badging)
    assert set(permissions) == {
        "android.permission.FOREGROUND_SERVICE", "android.permission.FOREGROUND_SERVICE_CONNECTED_DEVICE",
        "android.permission.POST_NOTIFICATIONS", "android.permission.WAKE_LOCK",
        "com.acceleratordeluxe.mikromanager.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION",
    }, "Review changed app permissions: " + str(permissions)
    with zipfile.ZipFile(apk) as package:
        names = set(package.namelist())
        locale_tree = subprocess.check_output([str(aapt), "dump", "xmltree", "--file",
            "res/xml/locales_config.xml", str(apk)], text=True, encoding="utf-8")
        declared = re.findall(r'android:name\([^)]*\)="([^"]+)"', locale_tree)
        released = json.loads((Path(__file__).resolve().parents[1] /
            "src/Localization/languages.json").read_text(encoding="utf-8"))["android"]
        assert declared == released, "Android system language list differs from the shared catalog"
        manifest = subprocess.check_output([str(aapt), "dump", "xmltree", "--file",
            "AndroidManifest.xml", str(apk)], text=True, encoding="utf-8")
        assert "android:localeConfig" in manifest, "System app-language support missing"
        assert "androidx.appcompat.app.AppLocalesMetadataHolderService" in manifest
        assert "autoStoreLocales" in manifest, "AndroidX language persistence missing"
        # AAPT accepts an empty vector, but Android throws "no path defined"
        # when loading it. Inspect compiled resources, not only file names.
        vectors = 0
        for name in sorted(names):
            if not name.startswith("res/drawable/") or not name.endswith(".xml"):
                continue
            tree = subprocess.check_output([str(aapt), "dump", "xmltree", "--file", name, str(apk)], text=True, encoding="utf-8")
            if re.search(r"E: vector\b", tree):
                assert "android:pathData" in tree, "Empty Android vector: " + name
                vectors += 1
        assert vectors >= 12, "Missing application vector icons"
        for path in ("res/mipmap-anydpi-v26/ic_launcher.xml", "res/mipmap-anydpi-v33/ic_launcher.xml",
                     "res/drawable/ic_launcher_foreground.xml", "res/drawable/ic_launcher_monochrome.xml",
                     "res/drawable/ic_stat_controller.xml", "res/drawable-nodpi-v4/dmm_launcher_artwork.png"):
            assert path in names, "Missing icon: " + path
        assert package.read("assets/Notices/THIRD-PARTY-NOTICES.md") == (Path(__file__).resolve().parents[1] / "ANDROID-NOTICES.md").read_bytes()
        for file in ("android-material-NOTICES.txt", "material-icons-Apache-2.0.txt", "dotnet-android-MIT.txt",
                     "dotnet-android-THIRD-PARTY-NOTICES.txt", "helvetica-x11-LICENSE.txt", "additional-copyright-notices.txt"):
            content = package.read("assets/Notices/LICENSES/" + file)
            assert len(content) > 100, "Empty notice: " + file
        assert any(b"com/google/android/material/button/MaterialButton" in package.read(name)
                   for name in names if re.fullmatch(r"classes\d*\.dex", name)), "Material Components missing from app"
    print("PASS Android APK: product identity, system app languages, drawable vector paths, adaptive/themed icons, supplied licenses and expected permissions")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("apk", type=Path)
    parser.add_argument("--android-sdk", required=True, type=Path)
    args = parser.parse_args()
    verify(args.apk, args.android_sdk)


if __name__ == "__main__":
    main()

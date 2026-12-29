"""Collect supplied license/notice files for Android runtime NuGet dependencies."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
OUTPUT = ROOT / "LICENSES/android-material-NOTICES.txt"


def collect():
    assets = json.loads((ROOT / "artifacts/obj/DeluxeMikroManager.Android/project.assets.json").read_text(encoding="utf-8"))
    cache = Path(os.environ.get("NUGET_PACKAGES", str(Path.home() / ".nuget/packages")))
    runtime = set()
    for target in assets["targets"].values():
        for name, data in target.items():
            if data.get("type") == "package" and any(path != "_._" and not path.endswith("/_._") for path in data.get("runtime", {})):
                runtime.add(name)
    texts = {}
    for name in sorted(runtime, key=str.lower):
        package = cache / assets["libraries"][name]["path"]
        metadata = ET.parse(next(package.glob("*.nuspec")))
        license_node = metadata.find(".//{*}license")
        if license_node is None or license_node.text not in ("MIT", "MIT AND Apache-2.0", "Apache-2.0", "BSD-3-Clause", "BSD-2-Clause"):
            raise ValueError("Review the license declaration for " + name)
        files = [p for p in package.iterdir() if p.is_file() and (p.name.lower().startswith("license") or p.name.lower().startswith("third-party-notices") or p.name.lower() == "notice")]
        if not files:
            raise ValueError("Missing supplied notices for " + name)
        for file in sorted(files):
            text = file.read_text(encoding="utf-8-sig").replace("\r\n", "\n").strip()
            digest = hashlib.sha256(text.encode("utf-8")).hexdigest()
            group = texts.setdefault(digest, {"text": text, "packages": []})
            group["packages"].append(name + " / " + file.name)
    sections = ["Android UI dependency licenses and notices\n\n" + "\n".join(sorted(runtime))]
    for group in texts.values():
        sections.append("Applies to:\n" + "\n".join(group["packages"]) + "\n\n" + group["text"])
    return "\n\n" + ("\n\n" + "=" * 72 + "\n\n").join(sections) + "\n", len(runtime)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()
    text, count = collect()
    if args.check:
        if not OUTPUT.exists() or OUTPUT.read_text(encoding="utf-8") != text:
            raise SystemExit("Android dependency notices changed; run scripts/collect_android_notices.py")
    else:
        OUTPUT.write_text(text, encoding="utf-8", newline="\n")
    print(f"PASS Android dependency notices: {count} runtime packages, duplicate texts grouped")


if __name__ == "__main__":
    main()

"""Create one identity for a complete local build, including all host processes."""
import argparse
from datetime import datetime, timezone
import hashlib
import json
from pathlib import Path
import subprocess
import uuid
import xml.etree.ElementTree as ET
from build_common import ROOT


def source_hash():
    names = subprocess.check_output(["git", "ls-files", "-z", "--cached", "--others", "--exclude-standard"], cwd=ROOT).decode("utf-8").split("\0")
    digest = hashlib.sha256()
    for name in sorted(set(filter(None, names))):
        path = ROOT / name
        if not path.is_file():
            continue
        digest.update(name.encode("utf-8") + b"\0")
        digest.update(hashlib.sha256(path.read_bytes()).digest())
    return digest.hexdigest()


def version():
    value = ET.parse(ROOT / "Version.props").findtext(".//ProductVersion")
    import re
    if not re.fullmatch(r"(?:0|[1-9][0-9]*)\.(?:0|[1-9][0-9]*)\.(?:0|[1-9][0-9]*)", value or "") or any(int(n)>65535 for n in value.split(".")):
        raise ValueError("ProductVersion must contain three integers, each 0..65535")
    return value


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--channel", choices=("development", "preview", "store", "github"), default="development")
    args = parser.parse_args()
    now = datetime.now(timezone.utc)
    revision = subprocess.check_output(["git", "rev-parse", "HEAD"], cwd=ROOT, text=True).strip()
    dirty = bool(subprocess.check_output(["git", "status", "--porcelain"], cwd=ROOT).strip())
    data = dict(schema=1, version=version(), buildId=now.strftime("%Y%m%dT%H%M%S%fZ")+"-"+uuid.uuid4().hex[:4],
                revision=revision, sourceHash=source_hash(), sourceModified=dirty, channel=args.channel,
                buildUtc=now.isoformat().replace("+00:00", "Z"))
    folder = ROOT / "artifacts/generated"
    folder.mkdir(parents=True, exist_ok=True)
    props = ET.Element("Project"); group = ET.SubElement(props, "PropertyGroup")
    for name, field in (("DmmBuildId","buildId"),("DmmRevision","revision"),("DmmSourceHash","sourceHash"),("DmmSourceModified","sourceModified"),("DmmChannel","channel"),("DmmBuildUtc","buildUtc")):
        ET.SubElement(group, name).text = str(data[field]).lower() if isinstance(data[field],bool) else str(data[field])
    (folder / "BuildIdentity.props").write_bytes(ET.tostring(props, encoding="utf-8")+b"\n")
    (ROOT / "artifacts/build-identity.json").write_text(json.dumps(data,indent=2)+"\n",encoding="utf-8")
    print("Build " + data["version"] + " / " + data["buildId"] + " / " + args.channel)


if __name__ == "__main__":
    main()

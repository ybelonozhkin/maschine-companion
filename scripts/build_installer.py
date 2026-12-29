"""Package the verified desktop payload with Inno Setup 7."""
import argparse
from datetime import datetime, timezone
from pathlib import Path
import hashlib
import json
import os
import re
import shutil
import tempfile
from build_common import ROOT, run
from stamp_build import source_hash, version

SKIP = {"companion.ini", "Start-Companion.cmd", "BUILD-INFO.json", "CONTRIBUTING.md",
        "ROADMAP.md", "CHANGELOG.md", "README.md"}


def stage(package, dest):
    info = json.loads((package / "BUILD-INFO.json").read_text(encoding="utf-8-sig"))
    if (info["version"] != version() or info["sourceModified"] or info["buildChannel"] != "github"
            or info["commit"] != run("git", "rev-parse", "HEAD", capture=True).strip()
            or run("git", "status", "--porcelain", capture=True).strip()
            or info["sourceHash"] != source_hash()):
        raise ValueError("Rebuild with Build.ps1 -Installer from the same clean revision.")
    payload = dest / "payload"
    payload.mkdir()
    for line in (package / "SHA256SUMS.txt").read_text("ascii").splitlines():
        digest, name = line.split("  ", 1)
        if not re.fullmatch(r"[a-zA-Z0-9_./+ -]+", name) or ".." in name.split("/") or name.startswith("/"):
            raise ValueError(name)
        src = package / name
        if not src.resolve().is_relative_to(package) or hashlib.sha256(src.read_bytes()).hexdigest() != digest:
            raise ValueError(name)
        if name in SKIP or name.startswith(("docs/development/", "apps/")):
            continue
        target = payload / name
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(src, target)
    for name in ("bin/MaschineCompanion.exe", "DeluxeMikroManager.Settings.exe", "companion.example.ini"):
        if not (payload / name).is_file():
            raise ValueError(name)
    (payload / "manager.install").write_text("Desktop\n", encoding="ascii")
    shutil.copyfile(ROOT / "LICENSE", payload / "LICENSE")
    license_file = payload / "LICENSES/windows-app-sdk-terms.txt"
    if license_file.read_bytes() != (ROOT / "LICENSES" / license_file.name).read_bytes():
        raise ValueError("Microsoft terms differ from the reviewed license.")
    intro = ("Deluxe Mikro Manager uses Microsoft Windows App SDK for its settings window.\n"
             "By accepting, you agree to the terms below for the included Microsoft components. "
             "The Manager source code remains under MIT. Other components retain their own licenses.\n\n")
    (dest / "Terms.txt").write_text(intro + license_file.read_text(encoding="utf-8-sig"), encoding="utf-8-sig")
    return info


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("package", type=Path)
    args = parser.parse_args()
    compiler = os.environ.get("DMM_ISCC") or shutil.which("iscc.exe")
    if not compiler or not Path(compiler).is_file():
        parser.error("Set DMM_ISCC to the Inno Setup 7 ISCC.exe path.")
    vswhere = Path(os.environ["ProgramFiles(x86)"]) / "Microsoft Visual Studio/Installer/vswhere.exe"
    vs = run(vswhere, "-latest", "-products", "*", "-requires",
             "Microsoft.VisualStudio.Component.VC.Tools.x86.x64", "-property", "installationPath", capture=True)
    toolset = (Path(vs.strip()) / "VC/Auxiliary/Build/Microsoft.VCToolsVersion.default.txt").read_text().strip()
    if not re.fullmatch(r"14\.\d+\.\d+", toolset):
        raise ValueError("Check VC runtime prerequisite for " + toolset)
    out = ROOT / "dist" / ("setup-" + datetime.now(timezone.utc).strftime("%Y%m%dT%H%M%S%fZ"))
    out.mkdir()
    with tempfile.TemporaryDirectory(prefix="DmmSetup-") as temp:
        info = stage(args.package.resolve(), Path(temp))
        run(compiler, "/Q", "/O" + str(out), "/DStage=" + temp, "/DProductVersion=" + version(),
            "/DVersionParts=" + version().replace(".", ","), "/DVcMinor=" + toolset.split(".")[1],
            ROOT / "packaging/windows/Manager.iss")
    exe, = out.glob("*.exe")
    digest = hashlib.sha256(exe.read_bytes()).hexdigest()
    (out / "SHA256SUMS.txt").write_text(f"{digest}  {exe.name}\n", encoding="ascii")
    (out / "setup-info.json").write_text(json.dumps(dict(commit=info["commit"], buildId=info["buildId"],
        toolset=toolset, sha256=digest, signed=False), indent=2), encoding="utf-8")
    print(exe)


if __name__ == "__main__":
    main()

"""Run the production portable DLLs and Live script tests without desktop SDKs."""
import re
import sys
import os
from pathlib import Path
import xml.etree.ElementTree as ET
from build_common import ROOT, dotnet, run


def check_boundaries():
    allowed = {ROOT / "src/Engine/DeluxeMikroManager.Engine.csproj",
               ROOT / "src/Live/DeluxeMikroManager.Live.csproj"}
    allowed.add(ROOT / "src/Diagnostics/DeluxeMikroManager.Diagnostics.csproj")
    allowed.add(ROOT / "src/Localization/DeluxeMikroManager.Localization.csproj")
    for project in allowed:
        tree = ET.parse(project)
        assert tree.findtext(".//TargetFramework") == "netstandard2.0", project
        for ref in tree.findall(".//ProjectReference"):
            assert (project.parent / ref.attrib["Include"].replace("\\", "/")).resolve() in allowed, ref.attrib
        assert not tree.findall(".//Compile"), f"Shared project must own its sources: {project}"
        forbidden = r"\b(?:DllImport|LibraryImport)\s*\(|\b(?:System\.Windows|System\.Drawing|Microsoft\.Win32|Android\.|AppKit\.|CoreMidi\.|CoreMIDI\.)"
        for source in project.parent.rglob("*.cs"):
            assert not re.search(forbidden, source.read_text(encoding="utf-8-sig")), source
    print("PASS portable source boundaries: no platform API/import or host reference", flush=True)


def check_path_case():
    # Windows accepts a mistyped path that fails on a case-sensitive Mac/Linux
    # checkout. Check declared shared inputs before a platform SDK is involved.
    def exact_path(source, name):
        relative = os.path.normpath(os.path.relpath(source.parent / name.replace("\\", "/"), ROOT))
        cursor = ROOT
        for part in Path(relative).parts:
            assert part in {entry.name for entry in cursor.iterdir()}, f"Missing/case-mismatched input: {source}: {name}"
            cursor /= part
        return cursor

    solution = ROOT / "DeluxeMikroManager.Portable.slnx"
    projects = set(ROOT.glob("src/*/*.csproj"))
    for item in ET.parse(solution).iter("Project"):
        projects.add(exact_path(solution, item.attrib["Path"]))
    for project in projects:
        for node in ET.parse(project).getroot().iter():
            if node.tag not in ("ProjectReference", "Compile", "EmbeddedResource"):
                continue
            for name in node.attrib.get("Include", "").split(";"):
                if not name or any(c in name for c in "*$?"):
                    continue
                exact_path(project, name)
    print("PASS exact path case for portable project references and linked inputs", flush=True)


def main():
    run(sys.executable,"scripts/localize.py","--check")
    run(sys.executable,"-m","unittest","discover","-s","tests","-p","test_localization_*.py")
    run(sys.executable,"-m","unittest","discover","-s","tests","-p","test_release_*.py")
    check_boundaries()
    check_path_case()
    sdk = dotnet()
    for name in ("Engine", "Live", "Localization", "Diagnostics"):
        project = ROOT / f"tests/{name}/DeluxeMikroManager.{name}.Tests.csproj"
        run(sdk, "restore", project, "--locked-mode", "--nologo")
        run(sdk, "build", project, "--no-restore", "-c", "Release", "--nologo")
        run(sdk, ROOT / f"artifacts/bin/DeluxeMikroManager.{name}.Tests/net10.0/DeluxeMikroManager.{name}.Tests.dll")
    run(sys.executable, "-m", "unittest", "discover", "-s", "tests", "-p", "test_ableton_*.py")


if __name__ == "__main__":
    main()

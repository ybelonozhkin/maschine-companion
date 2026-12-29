"""Small, standard-library helpers for local builds on Windows/macOS/Linux."""
import json
import os
from pathlib import Path
import re
import shutil
import subprocess

ROOT = Path(__file__).resolve().parent.parent


def run(*args, capture=False):
    return subprocess.run([str(a) for a in args], cwd=ROOT, check=True,
                          text=True, encoding="utf-8", errors="replace",
                          stderr=subprocess.STDOUT,
                          stdout=subprocess.PIPE if capture else None).stdout


def dotnet():
    configured = os.environ.get("DMM_DOTNET")
    candidates = [configured] if configured else []
    if os.name == "nt" and os.environ.get("LOCALAPPDATA"):
        candidates.append(str(Path(os.environ["LOCALAPPDATA"]) /
                              "DeluxeMikroManager-Dev/dotnet/dotnet.exe"))
    candidates.append(shutil.which("dotnet"))
    pinned = json.loads((ROOT / "global.json").read_text(encoding="utf-8-sig"))["sdk"]["version"]
    required = tuple(map(int, pinned.split(".")))
    for candidate in candidates:
        if not candidate or not Path(candidate).is_file():
            continue
        try:
            version = run(candidate, "--version", capture=True).strip()
            if not re.fullmatch(r"\d+\.\d+\.\d+", version):
                continue
            current = tuple(map(int, version.split(".")))
            if current[:2] == required[:2] and current[2] // 100 == required[2] // 100 and current >= required:
                return candidate
        except (OSError, subprocess.CalledProcessError):
            pass
    raise RuntimeError(f"Install SDK {pinned} (global.json), or set DMM_DOTNET to its executable.")

"""Opt-in Windows package smoke test. No controller or existing Companion allowed."""
import argparse
import ctypes
from ctypes import wintypes
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import time
import winreg


def check(condition, message):
    if not condition:
        raise RuntimeError(message)


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def startup_value():
    try:
        with winreg.OpenKey(winreg.HKEY_CURRENT_USER, r"Software\Microsoft\Windows\CurrentVersion\Run") as key:
            return winreg.QueryValueEx(key, "MaschineCompanion")
    except FileNotFoundError:
        return None


def midi_files():
    buffer = ctypes.create_unicode_buffer(32768)
    check(ctypes.windll.shell32.SHGetFolderPathW(None, 5, None, 0, buffer) == 0, "Cannot resolve Documents")
    folder = Path(buffer.value) / "Deluxe Mikro Manager" / "MIDI Autosave"
    return {p.name: digest(p) for p in folder.glob("*.mid")}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--package", required=True, type=Path)
    parser.add_argument("--evidence", type=Path)
    args = parser.parse_args()
    source = args.package.resolve()
    check((source / "BUILD-INFO.json").is_file(), "Pass an extracted development package")
    kernel = ctypes.WinDLL("kernel32", use_last_error=True)
    kernel.OpenMutexW.argtypes = [wintypes.DWORD, wintypes.BOOL, wintypes.LPCWSTR]
    kernel.OpenMutexW.restype = wintypes.HANDLE
    kernel.CloseHandle.argtypes = [wintypes.HANDLE]
    handle = kernel.OpenMutexW(0x100000, False, r"Local\MaschineCompanionLauncher")
    if handle:
        kernel.CloseHandle(handle)
        raise RuntimeError("Exit Companion before this test; otherwise a smoke launch could be a false success")
    check(ctypes.get_last_error() == 2, "Cannot establish Companion mutex state")
    inventory = subprocess.run([
        "powershell.exe", "-NoProfile", "-Command",
        "$ErrorActionPreference='Stop';[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false);"
        "Get-PnpDevice -PresentOnly | Where-Object {$_.InstanceId -match 'VID_17CC&PID_1700'} | "
        "Select-Object InstanceId | ConvertTo-Json"
    ], capture_output=True, encoding="utf-8", timeout=30, check=True)
    check(not inventory.stdout.strip(), "This test requires Mikro to be disconnected from Windows")
    root = args.evidence.resolve() if args.evidence else Path(tempfile.mkdtemp(prefix="DmmPackage-"))
    root.mkdir(parents=True, exist_ok=True)
    before_registry, before_midi = startup_value(), midi_files()
    records = []

    def run(executable, *arguments, timeout=20):
        start = time.monotonic()
        result = subprocess.run([str(executable), *arguments], cwd=os.environ["SystemRoot"],
                                capture_output=True, timeout=timeout, creationflags=subprocess.CREATE_NO_WINDOW)
        check(result.returncode == 0, f"{arguments}: exit {result.returncode}")
        records.append({"command": list(arguments), "exitCode": result.returncode,
                        "seconds": round(time.monotonic() - start, 3),
                        "stdout": result.stdout.decode(errors="replace"), "stderr": result.stderr.decode(errors="replace")})

    fresh = root / "fresh package 演奏"
    shutil.copytree(source, fresh)
    exe = fresh / "bin" / "MaschineCompanion.exe"
    config_hash = digest(fresh / "companion.ini")
    run(exe, "--self-test")
    run(exe, "--ni-self-test")
    run(exe, "--smoke")
    logs = list((fresh / "logs").glob("*.log"))
    check(logs, "Smoke exited without creating a package-local log")
    text = "\n".join(p.read_text(encoding="utf-8-sig") for p in logs)
    check("started hold=" in text and "stopped" in text, "Smoke did not actually start and stop the app")
    check(digest(fresh / "companion.ini") == config_hash, "First launch rewrote the packaged configuration")

    old = root / "previous settings"
    old.mkdir()
    # Legacy-style settings intentionally omit newer optional keys.
    (old / "companion.ini").write_text(
        "# keep this comment\nExecutable=C:\\Missing\\Maschine.exe\nEnableAbleton=true\n"
        "HoldMilliseconds=1500\nFixedVelocity=81\nBasicTempo=137\nDisplayDim=true\n", encoding="utf-8")
    (old / "devices.ini").write_text(
        "[Mikro.TEST0123]\nProfile=Basic\nMidiChannel=7\nPadBase=52\nKeyboardStart=48\n"
        "Root=0\nScaleIndex=2\nKeyboard=true\nScale=true\nFixedVelocity=81\nAftertouch=Polyphonic\n", encoding="utf-8")
    upgraded = root / "updated package 音楽"
    shutil.copytree(source, upgraded)
    for name in ("companion.ini", "devices.ini"):
        shutil.copy2(old / name, upgraded / name)
    hashes = {name: digest(old / name) for name in ("companion.ini", "devices.ini")}
    upgraded_exe = upgraded / "bin" / "MaschineCompanion.exe"
    run(upgraded_exe, "--smoke")
    for name, expected in hashes.items():
        check(digest(upgraded / name) == expected and digest(old / name) == expected, f"Upgrade changed {name}")
    upgraded_logs = list((upgraded / "logs").glob("*.log"))
    check(any("started hold=1500" in p.read_text(encoding="utf-8-sig") for p in upgraded_logs),
          "App did not load the copied configuration from its new root")
    env = dict(os.environ, DMM_SMOKE_ROOT=str(upgraded))
    profile = subprocess.run([
        "powershell.exe", "-NoProfile", "-Command",
        "$ErrorActionPreference='Stop';[void][Reflection.Assembly]::LoadFrom((Join-Path $env:DMM_SMOKE_ROOT 'bin\\DeluxeMikroManager.Engine.dll'));"
        "$store=New-Object BasicDeviceStore -ArgumentList $env:DMM_SMOKE_ROOT;"
        "$store.Load('TEST0123',$null) | Select-Object Channel,PadBase,KeyboardStart,ScaleIndex,FixedVelocity,Aftertouch | ConvertTo-Json"
    ], capture_output=True, text=True, timeout=20, check=True, env=env)
    saved = json.loads(profile.stdout)
    check((saved["Channel"], saved["PadBase"], saved["KeyboardStart"], saved["ScaleIndex"], saved["FixedVelocity"], saved["Aftertouch"])
          == (7, 52, 48, 2, 81, 2), "Copied controller profile did not retain its values")

    # A second instance must exit without producing another app log or closing the first.
    log_count = len(list((upgraded / "logs").glob("*.log")))
    first = subprocess.Popen([str(upgraded_exe)], cwd=os.environ["SystemRoot"], creationflags=subprocess.CREATE_NO_WINDOW)
    try:
        deadline = time.monotonic() + 10
        while time.monotonic() < deadline and len(list((upgraded / "logs").glob("*.log"))) == log_count:
            check(first.poll() is None, "First instance exited during startup")
            time.sleep(.1)
        check(len(list((upgraded / "logs").glob("*.log"))) == log_count + 1, "First instance did not start")
        run(upgraded_exe, "--smoke")
        check(first.poll() is None, "Duplicate launch closed the running instance")
        check(len(list((upgraded / "logs").glob("*.log"))) == log_count + 1, "Duplicate launch started another instance")
    finally:
        if first.poll() is None:
            run(upgraded_exe, "--exit")
            try:
                first.wait(timeout=15)
            except subprocess.TimeoutExpired:
                first.kill()
                raise RuntimeError("Packaged app did not honor --exit")
    check(first.returncode == 0, "Packaged app shutdown failed")
    check(startup_value() == before_registry, "Package launch changed Windows startup registration")
    check(midi_files() == before_midi, "Package checks changed existing MIDI autosaves")
    report = {"package": str(source), "build": json.loads((source / "BUILD-INFO.json").read_text(encoding="utf-8-sig")),
              "runs": records, "retainedProfile": saved, "startupUnchanged": True, "midiAutosavesUnchanged": True,
              "controllerRequired": False, "unicodePaths": True, "duplicateInstance": True}
    (root / "RESULTS.json").write_text(json.dumps(report, indent=2, ensure_ascii=False), encoding="utf-8")
    print(f"PASS packaged Windows launch/upgrade, Unicode paths, profile retention, single instance and shutdown: {root}")


if __name__ == "__main__":
    main()

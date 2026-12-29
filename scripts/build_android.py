"""Build a development Android APK without a PowerShell dependency; never publish."""
import argparse
from datetime import datetime, timezone
import hashlib
import json
import os
from pathlib import Path
import shutil
import sys
from build_common import ROOT, dotnet, run


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--android-sdk", default=os.environ.get("ANDROID_HOME") or os.environ.get("ANDROID_SDK_ROOT"))
    parser.add_argument("--java-sdk", default=os.environ.get("JAVA_HOME"))
    parser.add_argument("--install-serial", help="Explicit ADB target; omitted builds without installing")
    parser.add_argument("--bundle-code", type=int, help="Also prepare unsigned Play bundle inputs with this version code")
    args = parser.parse_args()
    if args.bundle_code is not None:
        if not 1 <= args.bundle_code <= 2100000000 or args.install_serial:
            parser.error("Use a positive Play version code and build without --install-serial.")
        if run("git", "status", "--porcelain", capture=True).strip():
            parser.error("Prepare bundle inputs from a clean checkout.")
    local = Path(os.environ["LOCALAPPDATA"]) / "DeluxeMikroManager-Dev/android" if os.name == "nt" and os.environ.get("LOCALAPPDATA") else None
    android = Path(args.android_sdk).expanduser() if args.android_sdk else local / "sdk" if local else None
    java = Path(args.java_sdk).expanduser() if args.java_sdk else local / "jdk21" if local else None
    if not android or not java or not android.is_dir() or not java.is_dir():
        parser.error("Set ANDROID_HOME and JAVA_HOME (JDK 21), or pass --android-sdk and --java-sdk; see apps/Android/README.md")
    run(sys.executable,"scripts/localize.py","--check")
    run(sys.executable,"scripts/stamp_build.py")
    sdk = dotnet()
    project = ROOT / "apps/Android/DeluxeMikroManager.Android.csproj"
    paths = [f"-p:AndroidSdkDirectory={android.resolve()}", f"-p:JavaSdkDirectory={java.resolve()}"]
    if args.bundle_code:
        paths += ["-p:AndroidPackageFormats=apk%3Baab", f"-p:ApplicationVersion={args.bundle_code}"]
    run(sdk, "restore", project, "--locked-mode", *paths)
    run(sys.executable, "scripts/collect_android_notices.py", "--check")
    run(sdk, "build", project, "--no-restore", "-c", "Release", "-m:1", "-nr:false", "-p:UseSharedCompilation=false", *paths)
    apk = ROOT / "artifacts/bin/DeluxeMikroManager.Android/net10.0-android36.0/android-arm64/com.acceleratordeluxe.mikromanager-Signed.apk"
    if not apk.is_file():
        raise RuntimeError("Signed Android APK not found")
    run(sys.executable, "scripts/verify_android_package.py", apk, "--android-sdk", android)
    if args.bundle_code:
        import zipfile
        bundle = apk.with_name(apk.name.replace("-Signed.apk", ".aab"))
        with zipfile.ZipFile(bundle) as archive:
            names = archive.namelist()
            if "base/manifest/AndroidManifest.xml" not in names or any(
                    n.upper().startswith("META-INF/") and n.upper().endswith((".RSA", ".DSA", ".EC", ".SF")) for n in names):
                raise ValueError("Expected an unsigned Android App Bundle")
        aapt = android / "build-tools/36.0.0" / ("aapt2.exe" if os.name == "nt" else "aapt2")
        if f"versionCode='{args.bundle_code}'" not in run(aapt, "dump", "badging", apk, capture=True).splitlines()[0]:
            raise ValueError("Check the generated Android version code")
        folder = ROOT / "dist" / ("android-inputs-" + str(args.bundle_code) + "-" +
                                  datetime.now(timezone.utc).strftime("%Y%m%dT%H%M%S%fZ"))
        folder.mkdir(parents=True)
        for source, target in [(bundle, "play-unsigned.aab"), (apk, "local-test-only.apk")]:
            shutil.copyfile(source, folder / target)
        metadata = json.loads((ROOT / "artifacts/build-identity.json").read_text(encoding="utf-8"))
        metadata.update(versionCode=args.bundle_code, readyToPublish=False,
                        hashes={p.name: hashlib.sha256(p.read_bytes()).hexdigest() for p in folder.iterdir()})
        (folder / "inputs.json").write_text(json.dumps(metadata, indent=2), encoding="utf-8")
        print("Local signing inputs only:", folder)
        return
    stamp = datetime.now(timezone.utc).strftime("%Y%m%dT%H%M%S%fZ")
    destination = ROOT / f"dist/android-personal-{stamp}"
    destination.mkdir(parents=True, exist_ok=False)
    output = destination / "Deluxe-Mikro-Manager-personal-arm64.apk"
    shutil.copy2(apk, output)
    digest = hashlib.sha256(output.read_bytes()).hexdigest()
    (destination / "SHA256SUMS.txt").write_text(f"{digest}  {output.name}\n", encoding="ascii")
    info = dict(revision=run("git", "rev-parse", "HEAD", capture=True).strip(),
                dirty=bool(run("git", "status", "--porcelain", capture=True).strip()),
                configuration="Release", target="net10.0-android36.0", architecture="arm64",
                personalBeta=True, sha256=digest)
    info["buildIdentity"] = json.loads((ROOT / "artifacts/build-identity.json").read_text(encoding="utf-8"))
    info["sdkVersion"] = run(sdk, "--version", capture=True).strip()
    info["workloadInfo"] = run(sdk, "workload", "--info", capture=True).strip()
    (destination / "BUILDINFO.json").write_text(json.dumps(info, indent=2) + "\n", encoding="utf-8")
    if args.install_serial:
        adb = android / "platform-tools" / ("adb.exe" if os.name == "nt" else "adb")
        run(adb, "-s", args.install_serial, "install", "--no-incremental", "-r", output)
    print(output)


if __name__ == "__main__":
    main()
